using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ByteBoard.Data;
using ByteBoard.Models;
using ByteBoard.ViewModels;
using System.Security.Claims;

namespace ByteBoard.Controllers
{
    public class ThreadsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ThreadsController> _logger;

        public ThreadsController(ApplicationDbContext context, ILogger<ThreadsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /threads/details/{id}/{slug}
        [Route("threads/details/{id:int}/{slug}")]
        public async Task<IActionResult> Details(int id, string slug)
        {
            try
            {
                var thread = await _context.Threads
                    .Include(t => t.Board)
                    .Include(t => t.ApplicationUser)
                    .Include(t => t.Posts.OrderBy(p => p.CreatedAt))
                        .ThenInclude(p => p.ApplicationUser)
                    .Include(t => t.Posts)
                        .ThenInclude(p => p.File)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(t => t.ThreadId == id);

                if (thread == null)
                {
                    _logger.LogWarning("Thread {ThreadId} not found", id);
                    return NotFound();
                }

                if (!string.Equals(thread.Slug, slug, StringComparison.OrdinalIgnoreCase))
                    return RedirectToAction(nameof(Details), new { id = thread.ThreadId, slug = thread.Slug });

                var allBoards = await _context.Boards
                    .Include(b => b.Threads)
                    .OrderBy(b => b.BoardName)
                    .AsNoTracking()
                    .ToListAsync();

                var viewModel = new ThreadViewModel
                {
                    Thread = thread,
                    AllBoards = allBoards
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading thread {ThreadId}", id);
                return View("Error");
            }
        }

        // GET: /threads/create?boardId=1
        public async Task<IActionResult> Create(int boardId)
        {
            var board = await _context.Boards.FindAsync(boardId);

            if (board == null)
            {
                _logger.LogWarning("Board {BoardId} not found when creating thread", boardId);
                return NotFound();
            }

            var thread = new BoardThread
            {
                BoardId = boardId,
                ThreadName = string.Empty,
                ThreadDescription = string.Empty
            };

            ViewBag.BoardName = board.BoardName;
            ViewBag.BoardSlug = board.Slug;
            return View("CreateEdit", thread);
        }

        // POST: /threads/create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("BoardId,ThreadName,ThreadDescription")] BoardThread thread)
        {
            ModelState.Remove("Slug");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("Posts");
            ModelState.Remove("ApplicationUser");
            ModelState.Remove("Board");

            if (ModelState.IsValid)
            {
                try
                {
                    // Attach user if logged in, otherwise post is anonymous
                    thread.ApplicationUserId = User.Identity?.IsAuthenticated == true
                        ? User.FindFirstValue(ClaimTypes.NameIdentifier)
                        : null;
                    thread.CreatedAt = DateTimeOffset.UtcNow;

                    _context.Add(thread);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {User} created thread '{ThreadName}' (ID: {ThreadId}) in board {BoardId}",
                        User.Identity?.Name, thread.ThreadName, thread.ThreadId, thread.BoardId);

                    TempData["SuccessMessage"] = $"Thread '{thread.ThreadName}' created successfully!";
                    return RedirectToAction(nameof(Details), new { id = thread.ThreadId, slug = thread.Slug });
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error creating thread '{ThreadName}'", thread.ThreadName);
                    ModelState.AddModelError("", "A database error occurred while creating the thread.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating thread '{ThreadName}'", thread.ThreadName);
                    ModelState.AddModelError("", "An unexpected error occurred while creating the thread.");
                }
            }

            var board = await _context.Boards.FindAsync(thread.BoardId);
            ViewBag.BoardName = board?.BoardName;
            ViewBag.BoardSlug = board?.Slug;
            return View("CreateEdit", thread);
        }
    }
}
