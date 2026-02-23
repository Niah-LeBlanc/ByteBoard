using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ByteBoard.Data;
using ByteBoard.Models;

namespace ByteBoard.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Moderator")]
    public class AdminThreadsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminThreadsController> _logger;

        public AdminThreadsController(ApplicationDbContext context, ILogger<AdminThreadsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: Admin/AdminThreads/Edit/5/thread-slug
        [Route("admin/adminthreads/edit/{id:int}/{slug}")]
        public async Task<IActionResult> Edit(int id, string slug)
        {
            try
            {
                var thread = await _context.Threads
                    .Include(t => t.Posts)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.ThreadId == id);

                if (thread == null)
                {
                    _logger.LogWarning("Thread {ThreadId} not found for editing", id);
                    return NotFound();
                }

                if (!string.Equals(thread.Slug, slug, StringComparison.OrdinalIgnoreCase))
                    return RedirectToAction(nameof(Edit), new { id = thread.ThreadId, slug = thread.Slug });

                return View("~/Views/Threads/CreateEdit.cshtml", thread);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading thread {ThreadId} for editing", id);
                return View("Error");
            }
        }

        // POST: Admin/AdminThreads/Edit/5/thread-slug
        [HttpPost]
        [Route("admin/adminthreads/edit/{id:int}/{slug}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string slug, [Bind("ThreadId,BoardId,ThreadName,ThreadDescription,CreatedAt")] BoardThread thread)
        {
            if (id != thread.ThreadId)
            {
                _logger.LogWarning("ThreadId mismatch: URL={UrlId}, Model={ModelId}", id, thread.ThreadId);
                return NotFound();
            }

            ModelState.Remove("Slug");
            ModelState.Remove("UpdatedAt");
            ModelState.Remove("Posts");
            ModelState.Remove("ApplicationUser");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingThread = await _context.Threads.FindAsync(id);

                    if (existingThread == null)
                    {
                        _logger.LogWarning("Thread {ThreadId} not found during update", id);
                        return NotFound();
                    }

                    existingThread.ThreadName = thread.ThreadName;
                    existingThread.ThreadDescription = thread.ThreadDescription;
                    existingThread.UpdatedAt = DateTimeOffset.UtcNow;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {User} updated thread '{ThreadName}' (ID: {ThreadId})",
                        User.Identity?.Name, thread.ThreadName, thread.ThreadId);

                    TempData["SuccessMessage"] = $"Thread '{thread.ThreadName}' updated successfully!";
                    return RedirectToAction("Details", "Threads", new { area = "", id = thread.ThreadId, slug = existingThread.Slug });
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!await ThreadExistsAsync(thread.ThreadId))
                    {
                        _logger.LogWarning("Thread {ThreadId} was deleted during update", thread.ThreadId);
                        return NotFound();
                    }

                    _logger.LogError(ex, "Concurrency error updating thread {ThreadId}", thread.ThreadId);
                    ModelState.AddModelError("", "The thread was modified by another user. Please refresh and try again.");
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error updating thread {ThreadId}", thread.ThreadId);
                    ModelState.AddModelError("", "A database error occurred while updating the thread.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating thread {ThreadId}", thread.ThreadId);
                    ModelState.AddModelError("", "An unexpected error occurred while updating the thread.");
                }
            }

            return View("~/Views/Threads/CreateEdit.cshtml", thread);
        }

        // GET: Admin/AdminThreads/Delete/5/thread-slug
        [Route("admin/adminthreads/delete/{id:int}/{slug}")]
        public async Task<IActionResult> Delete(int id, string slug)
        {
            try
            {
                var thread = await _context.Threads
                    .Include(t => t.ApplicationUser)
                    .Include(t => t.Posts)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.ThreadId == id);

                if (thread == null)
                {
                    _logger.LogWarning("Thread {ThreadId} not found for deletion", id);
                    return NotFound();
                }

                if (!string.Equals(thread.Slug, slug, StringComparison.OrdinalIgnoreCase))
                    return RedirectToAction(nameof(Delete), new { id = thread.ThreadId, slug = thread.Slug });

                return View(thread);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading thread {ThreadId} for deletion", id);
                return View("Error");
            }
        }

        // POST: Admin/AdminThreads/Delete/5/thread-slug
        [HttpPost, ActionName("Delete")]
        [Route("admin/adminthreads/delete/{id:int}/{slug}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, string slug)
        {
            try
            {
                var thread = await _context.Threads
                    .Include(t => t.Board)
                    .FirstOrDefaultAsync(t => t.ThreadId == id);

                if (thread == null)
                {
                    _logger.LogWarning("Thread {ThreadId} not found during deletion", id);
                    return NotFound();
                }

                var threadName = thread.ThreadName;
                var boardId = thread.BoardId;
                var boardSlug = thread.Board?.Slug;

                _context.Threads.Remove(thread);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} deleted thread '{ThreadName}' (ID: {ThreadId})",
                    User.Identity?.Name, threadName, id);

                TempData["SuccessMessage"] = $"Thread '{threadName}' deleted successfully!";
                return RedirectToAction("Board", "Boards", new { area = "", id = boardId, slug = boardSlug });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting thread {ThreadId}", id);
                TempData["ErrorMessage"] = "An error occurred while deleting the thread.";
                return RedirectToAction(nameof(Delete), new { id, slug });
            }
        }

        // POST: Admin/AdminThreads/SoftDelete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete(int id)
        {
            try
            {
                var thread = await _context.Threads
                    .Include(t => t.Board)
                    .FirstOrDefaultAsync(t => t.ThreadId == id);

                if (thread == null)
                {
                    _logger.LogWarning("Thread {ThreadId} not found for soft deletion", id);
                    return NotFound();
                }

                thread.IsDeleted = true;
                thread.DeletedAt = DateTimeOffset.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} soft deleted thread '{ThreadName}' (ID: {ThreadId})",
                    User.Identity?.Name, thread.ThreadName, id);

                TempData["SuccessMessage"] = $"Thread '{thread.ThreadName}' has been hidden. You can restore it at any time.";
                return RedirectToAction("Board", "Boards", new { area = "", id = thread.BoardId, slug = thread.Board?.Slug });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting thread {ThreadId}", id);
                TempData["ErrorMessage"] = "An error occurred while hiding the thread.";
                return RedirectToAction(nameof(Delete), new { id, slug = string.Empty });
            }
        }

        // POST: Admin/AdminThreads/Restore/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            try
            {
                var thread = await _context.Threads
                    .Include(t => t.Board)
                    .FirstOrDefaultAsync(t => t.ThreadId == id);

                if (thread == null)
                {
                    _logger.LogWarning("Thread {ThreadId} not found for restore", id);
                    return NotFound();
                }

                thread.IsDeleted = false;
                thread.DeletedAt = null;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} restored thread '{ThreadName}' (ID: {ThreadId})",
                    User.Identity?.Name, thread.ThreadName, id);

                TempData["SuccessMessage"] = $"Thread '{thread.ThreadName}' has been restored.";
                return RedirectToAction("Details", "Threads", new { area = "", id = thread.ThreadId, slug = thread.Slug });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring thread {ThreadId}", id);
                TempData["ErrorMessage"] = "An error occurred while restoring the thread.";
                return RedirectToAction("Index", "Boards", new { area = "" });
            }
        }

        private async Task<bool> ThreadExistsAsync(int id)
        {
            return await _context.Threads.AnyAsync(t => t.ThreadId == id);
        }
    }
}
