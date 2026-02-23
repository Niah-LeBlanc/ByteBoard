using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ByteBoard.Data;
using ByteBoard.Models;
using System.Security.Claims;

namespace ByteBoard.Controllers
{
    public class PostsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PostsController> _logger;

        private static readonly string[] AllowedMimeTypes = { "text/plain", "text/markdown", "text/csv" };
        private const int MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

        public PostsController(ApplicationDbContext context, ILogger<PostsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /posts/create?threadId=1
        public async Task<IActionResult> Create(int threadId)
        {
            var thread = await _context.Threads
                .Include(t => t.Board)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.ThreadId == threadId);

            if (thread == null)
            {
                _logger.LogWarning("Thread {ThreadId} not found when creating post", threadId);
                return NotFound();
            }

            var post = new Post
            {
                ThreadId = threadId,
                PostTitle = string.Empty,
                PostContent = string.Empty
            };

            SetThreadViewBag(thread);
            return View("CreateEdit", post);
        }

        // POST: /posts/create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ThreadId,PostTitle,PostContent")] Post post)
        {
            ModelState.Remove("Thread");
            ModelState.Remove("ApplicationUser");
            ModelState.Remove("FavoritedBy");
            ModelState.Remove("File");
            ModelState.Remove("CreatedAt");

            if (ModelState.IsValid)
            {
                try
                {
                    post.ApplicationUserId = User.Identity?.IsAuthenticated == true
                        ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                        : null;
                    post.CreatedAt = DateTimeOffset.UtcNow;

                    // Handle optional file attachment
                    var attachment = Request.Form.Files.GetFile("attachment");
                    if (attachment != null && attachment.Length > 0)
                    {
                        if (attachment.Length > MaxFileSizeBytes)
                        {
                            ModelState.AddModelError("", "File exceeds the 5 MB limit.");
                            await PopulateThreadViewBag(post.ThreadId);
                            return View("CreateEdit", post);
                        }

                        if (!AllowedMimeTypes.Contains(attachment.ContentType))
                        {
                            ModelState.AddModelError("", "Only text files are allowed (.txt, .md, .csv).");
                            await PopulateThreadViewBag(post.ThreadId);
                            return View("CreateEdit", post);
                        }

                        using var ms = new MemoryStream();
                        await attachment.CopyToAsync(ms);
                        post.File = new PostFile
                        {
                            FileName = Path.GetFileName(attachment.FileName),
                            FileType = attachment.ContentType,
                            FileContent = ms.ToArray(),
                            Post = post
                        };
                    }

                    _context.Add(post);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {User} created post '{PostTitle}' (ID: {PostId}) in thread {ThreadId}",
                        User.Identity?.Name ?? "Anonymous", post.PostTitle, post.PostId, post.ThreadId);

                    TempData["SuccessMessage"] = $"Post '{post.PostTitle}' created successfully!";

                    var thread = await _context.Threads.FindAsync(post.ThreadId);
                    return RedirectToAction("Details", "Threads", new { area = "", id = post.ThreadId, slug = thread?.Slug });
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error creating post '{PostTitle}'", post.PostTitle);
                    ModelState.AddModelError("", "A database error occurred while creating the post.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating post '{PostTitle}'", post.PostTitle);
                    ModelState.AddModelError("", "An unexpected error occurred while creating the post.");
                }
            }

            await PopulateThreadViewBag(post.ThreadId);
            return View("CreateEdit", post);
        }

        // GET: /posts/getfile/{postId}
        public async Task<IActionResult> GetFile(int postId)
        {
            var file = await _context.Files
                .AsNoTracking()
                .FirstOrDefaultAsync(f => f.PostId == postId);

            if (file == null)
                return NotFound();

            return File(file.FileContent, file.FileType, file.FileName);
        }

        // ---------- Helpers ----------

        private void SetThreadViewBag(BoardThread thread)
        {
            ViewBag.ThreadName = thread.ThreadName;
            ViewBag.ThreadSlug = thread.Slug;
            ViewBag.ThreadId = thread.ThreadId;
            ViewBag.BoardSlug = thread.Board?.Slug;
            ViewBag.BoardId = thread.BoardId;
        }

        private async Task PopulateThreadViewBag(int threadId)
        {
            var thread = await _context.Threads
                .Include(t => t.Board)
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.ThreadId == threadId);

            ViewBag.ThreadName = thread?.ThreadName;
            ViewBag.ThreadSlug = thread?.Slug;
            ViewBag.ThreadId = thread?.ThreadId;
            ViewBag.BoardSlug = thread?.Board?.Slug;
            ViewBag.BoardId = thread?.BoardId;
        }
    }
}
