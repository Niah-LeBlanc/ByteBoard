using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ByteBoard.Data;
using ByteBoard.Models;

namespace ByteBoard.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Moderator")]
    public class AdminPostsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminPostsController> _logger;

        private const int MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        public AdminPostsController(ApplicationDbContext context, ILogger<AdminPostsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Admin/AdminPosts/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var post = await _context.Posts
                    .Include(p => p.Thread)
                        .ThenInclude(t => t.Board)
                    .Include(p => p.File)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PostId == id);

                if (post == null)
                {
                    _logger.LogWarning("Post {PostId} not found for editing", id);
                    return NotFound();
                }

                ViewBag.ThreadSlug = post.Thread?.Slug;
                ViewBag.ThreadName = post.Thread?.ThreadName;
                ViewBag.ThreadId = post.ThreadId;
                return View("~/Views/Posts/CreateEdit.cshtml", post);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading post {PostId} for editing", id);
                return View("Error");
            }
        }

        // POST: Admin/AdminPosts/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("PostId,ThreadId,PostTitle,PostContent,CreatedAt")] Post post)
        {
            if (id != post.PostId)
            {
                _logger.LogWarning("PostId mismatch: URL={UrlId}, Model={ModelId}", id, post.PostId);
                return NotFound();
            }

            ModelState.Remove("Thread");
            ModelState.Remove("ApplicationUser");
            ModelState.Remove("FavoritedBy");
            ModelState.Remove("File");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingPost = await _context.Posts.FindAsync(id);

                    if (existingPost == null)
                    {
                        _logger.LogWarning("Post {PostId} not found during update", id);
                        return NotFound();
                    }

                    existingPost.PostTitle = post.PostTitle;
                    existingPost.PostContent = post.PostContent;
                    existingPost.UpdatedAt = DateTimeOffset.UtcNow;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {User} updated post '{PostTitle}' (ID: {PostId})",
                        User.Identity?.Name, post.PostTitle, post.PostId);

                    TempData["SuccessMessage"] = $"Post '{post.PostTitle}' updated successfully!";

                    var thread = await _context.Threads.FindAsync(post.ThreadId);
                    return RedirectToAction("Details", "Threads", new { area = "", id = post.ThreadId, slug = thread?.Slug });
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!await PostExistsAsync(post.PostId))
                    {
                        _logger.LogWarning("Post {PostId} was deleted during update", post.PostId);
                        return NotFound();
                    }

                    _logger.LogError(ex, "Concurrency error updating post {PostId}", post.PostId);
                    ModelState.AddModelError("", "The post was modified by another user. Please refresh and try again.");
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error updating post {PostId}", post.PostId);
                    ModelState.AddModelError("", "A database error occurred while updating the post.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating post {PostId}", post.PostId);
                    ModelState.AddModelError("", "An unexpected error occurred while updating the post.");
                }
            }

            var threadFallback = await _context.Threads
                .Include(t => t.Board)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.ThreadId == post.ThreadId);

            ViewBag.ThreadSlug = threadFallback?.Slug;
            ViewBag.ThreadName = threadFallback?.ThreadName;
            ViewBag.ThreadId = post.ThreadId;
            return View("~/Views/Posts/CreateEdit.cshtml", post);
        }

        // GET: Admin/AdminPosts/Delete/5
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var post = await _context.Posts
                    .Include(p => p.ApplicationUser)
                    .Include(p => p.Thread)
                    .Include(p => p.File)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(p => p.PostId == id);

                if (post == null)
                {
                    _logger.LogWarning("Post {PostId} not found for deletion", id);
                    return NotFound();
                }

                ViewBag.ThreadSlug = post.Thread?.Slug;
                return View(post);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading post {PostId} for deletion", id);
                return View("Error");
            }
        }

        // POST: Admin/AdminPosts/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                var post = await _context.Posts
                    .Include(p => p.Thread)
                    .FirstOrDefaultAsync(p => p.PostId == id);

                if (post == null)
                {
                    _logger.LogWarning("Post {PostId} not found during deletion", id);
                    return NotFound();
                }

                var postTitle = post.PostTitle;
                var threadId = post.ThreadId;
                var threadSlug = post.Thread?.Slug;

                _context.Posts.Remove(post);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} deleted post '{PostTitle}' (ID: {PostId})",
                    User.Identity?.Name, postTitle, id);

                TempData["SuccessMessage"] = $"Post '{postTitle}' deleted successfully!";
                return RedirectToAction("Details", "Threads", new { area = "", id = threadId, slug = threadSlug });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting post {PostId}", id);
                TempData["ErrorMessage"] = "An error occurred while deleting the post.";
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // POST: Admin/AdminPosts/SoftDelete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(int id)
        {
            try
            {
                var post = await _context.Posts
                    .Include(p => p.Thread)
                    .FirstOrDefaultAsync(p => p.PostId == id);

                if (post == null)
                {
                    _logger.LogWarning("Post {PostId} not found for soft deletion", id);
                    return NotFound();
                }

                post.IsDeleted = true;
                post.DeletedAt = DateTimeOffset.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} soft deleted post '{PostTitle}' (ID: {PostId})",
                    User.Identity?.Name, post.PostTitle, id);

                TempData["SuccessMessage"] = $"Post '{post.PostTitle}' has been hidden.";
                return RedirectToAction("Details", "Threads", new { area = "", id = post.ThreadId, slug = post.Thread?.Slug });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting post {PostId}", id);
                TempData["ErrorMessage"] = "An error occurred while hiding the post.";
                return RedirectToAction(nameof(Delete), new { id });
            }
        }

        // POST: Admin/AdminPosts/Restore/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            try
            {
                var post = await _context.Posts
                    .Include(p => p.Thread)
                    .FirstOrDefaultAsync(p => p.PostId == id);

                if (post == null)
                {
                    _logger.LogWarning("Post {PostId} not found for restore", id);
                    return NotFound();
                }

                post.IsDeleted = false;
                post.DeletedAt = null;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} restored post '{PostTitle}' (ID: {PostId})",
                    User.Identity?.Name, post.PostTitle, id);

                TempData["SuccessMessage"] = $"Post '{post.PostTitle}' has been restored.";
                return RedirectToAction("Details", "Threads", new { area = "", id = post.ThreadId, slug = post.Thread?.Slug });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring post {PostId}", id);
                TempData["ErrorMessage"] = "An error occurred while restoring the post.";
                return RedirectToAction("Index", "Boards", new { area = "" });
            }
        }

        private async Task<bool> PostExistsAsync(int id)
        {
            return await _context.Posts.AnyAsync(p => p.PostId == id);
        }
    }
}
