using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ByteBoard.Data;
using ByteBoard.Models;

namespace ByteBoard.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,Moderator")]
    public class AdminBoardsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AdminBoardsController> _logger;

        public AdminBoardsController( ApplicationDbContext context, ILogger<AdminBoardsController> logger )
        {
            _context = context;
            _logger = logger;
        }

        // GET: Admin/AdminBoards/Create
        public IActionResult Create()
        {
            return View("CreateEdit", new Board { BoardDescription = string.Empty });
        }

        // POST: Admin/AdminBoards/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create( [Bind("BoardName,BoardDescription")] Board board )
        {
            ModelState.Remove("Slug");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("Threads");

            if (ModelState.IsValid)
            {
                try
                {
                    board.CreatedAt = DateTimeOffset.UtcNow;
                    _context.Add(board);
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {User} created board '{BoardName}' (ID: {BoardId})",
                        User.Identity?.Name, board.BoardName, board.BoardId);

                    TempData["SuccessMessage"] = $"Board '{board.BoardName}' created successfully!";
                    return RedirectToAction("Index", "Boards", new { area = "" });
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error creating board '{BoardName}'", board.BoardName);
                    ModelState.AddModelError("", "A database error occurred. The board slug may already exist.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating board '{BoardName}'", board.BoardName);
                    ModelState.AddModelError("", "An unexpected error occurred while creating the board.");
                }
            }

            return View("CreateEdit", board);
        }

        // GET: Admin/AdminBoards/Edit/5/board-slug
        [Route("admin/adminboards/edit/{id:int}/{slug}")]
        public async Task<IActionResult> Edit( int id, string slug )
        {
            try
            {
                var board = await _context.Boards
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.BoardId == id);

                if (board == null)
                {
                    _logger.LogWarning("Board {BoardId} not found for editing", id);
                    return NotFound();
                }

                if (!string.Equals(board.Slug, slug, StringComparison.OrdinalIgnoreCase))
                    return RedirectToAction(nameof(Edit), new { id = board.BoardId, slug = board.Slug });

                return View("CreateEdit", board);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading board {BoardId} for editing", id);
                return View("Error");
            }
        }

        // POST: Admin/AdminBoards/Edit/5/board-slug
        [HttpPost]
        [Route("admin/adminboards/edit/{id:int}/{slug}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit( int id, string slug, [Bind("BoardId,BoardName,BoardDescription,CreatedAt")] Board board )
        {
            if (id != board.BoardId)
            {
                _logger.LogWarning("BoardId mismatch: URL={UrlId}, Model={ModelId}", id, board.BoardId);
                return NotFound();
            }

            ModelState.Remove("Slug");
            ModelState.Remove("UpdatedAt");
            ModelState.Remove("Threads");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingBoard = await _context.Boards.FindAsync(id);

                    if (existingBoard == null)
                    {
                        _logger.LogWarning("Board {BoardId} not found during update", id);
                        return NotFound();
                    }

                    existingBoard.BoardName = board.BoardName;
                    existingBoard.BoardDescription = board.BoardDescription;
                    existingBoard.UpdatedAt = DateTimeOffset.UtcNow;

                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {User} updated board '{BoardName}' (ID: {BoardId})",
                        User.Identity?.Name, board.BoardName, board.BoardId);

                    TempData["SuccessMessage"] = $"Board '{board.BoardName}' updated successfully!";

                    // Fixed: action is "Board" not "Details"
                    return RedirectToAction("Board", "Boards", new { area = "", id = board.BoardId, slug = existingBoard.Slug });
                }
                catch (DbUpdateConcurrencyException ex)
                {
                    if (!await BoardExistsAsync(board.BoardId))
                    {
                        _logger.LogWarning("Board {BoardId} was deleted during update", board.BoardId);
                        return NotFound();
                    }

                    _logger.LogError(ex, "Concurrency error updating board {BoardId}", board.BoardId);
                    ModelState.AddModelError("", "The board was modified by another user. Please refresh and try again.");
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Database error updating board {BoardId}", board.BoardId);
                    ModelState.AddModelError("", "A database error occurred while updating the board.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error updating board {BoardId}", board.BoardId);
                    ModelState.AddModelError("", "An unexpected error occurred while updating the board.");
                }
            }

            return View("CreateEdit", board);
        }

        // GET: Admin/AdminBoards/Delete/5/board-slug
        [Route("admin/adminboards/delete/{id:int}/{slug}")]
        public async Task<IActionResult> Delete( int id, string slug )
        {
            try
            {
                var board = await _context.Boards
                    .Include(b => b.Threads)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.BoardId == id);

                if (board == null)
                {
                    _logger.LogWarning("Board {BoardId} not found for deletion", id);
                    return NotFound();
                }

                if (!string.Equals(board.Slug, slug, StringComparison.OrdinalIgnoreCase))
                    return RedirectToAction(nameof(Delete), new { id = board.BoardId, slug = board.Slug });

                return View(board);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading board {BoardId} for deletion", id);
                return View("Error");
            }
        }

        // POST: Admin/AdminBoards/Delete/5/board-slug
        [HttpPost, ActionName("Delete")]
        [Route("admin/adminboards/delete/{id:int}/{slug}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed( int id, string slug )
        {
            try
            {
                var board = await _context.Boards.FindAsync(id);

                if (board == null)
                {
                    _logger.LogWarning("Board {BoardId} not found during deletion", id);
                    return NotFound();
                }

                var boardName = board.BoardName;
                _context.Boards.Remove(board);
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} deleted board '{BoardName}' (ID: {BoardId})",
                    User.Identity?.Name, boardName, id);

                TempData["SuccessMessage"] = $"Board '{boardName}' deleted successfully!";
                return RedirectToAction("Index", "Boards", new { area = "" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting board {BoardId}", id);
                TempData["ErrorMessage"] = "An error occurred while deleting the board.";
                return RedirectToAction(nameof(Delete), new { id, slug });
            }
        }

        // POST: Admin/AdminBoards/SoftDelete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SoftDelete( int id )
        {
            try
            {
                var board = await _context.Boards.FindAsync(id);

                if (board == null)
                {
                    _logger.LogWarning("Board {BoardId} not found for soft deletion", id);
                    return NotFound();
                }

                board.IsDeleted = true;
                board.DeletedAt = DateTimeOffset.UtcNow;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} soft deleted board '{BoardName}' (ID: {BoardId})",
                    User.Identity?.Name, board.BoardName, id);

                TempData["SuccessMessage"] = $"Board '{board.BoardName}' has been hidden. You can restore it at any time.";
                return RedirectToAction("Index", "Boards", new { area = "" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error soft deleting board {BoardId}", id);
                TempData["ErrorMessage"] = "An error occurred while hiding the board.";
                return RedirectToAction(nameof(Delete), new { id, slug = string.Empty });
            }
        }

        // POST: Admin/AdminBoards/Restore/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore( int id )
        {
            try
            {
                var board = await _context.Boards.FindAsync(id);

                if (board == null)
                {
                    _logger.LogWarning("Board {BoardId} not found for restore", id);
                    return NotFound();
                }

                board.IsDeleted = false;
                board.DeletedAt = null;
                await _context.SaveChangesAsync();

                _logger.LogInformation("User {User} restored board '{BoardName}' (ID: {BoardId})",
                    User.Identity?.Name, board.BoardName, id);

                TempData["SuccessMessage"] = $"Board '{board.BoardName}' has been restored.";
                return RedirectToAction("Index", "Boards", new { area = "" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error restoring board {BoardId}", id);
                TempData["ErrorMessage"] = "An error occurred while restoring the board.";
                return RedirectToAction("Index", "Boards", new { area = "" });
            }
        }

        private async Task<bool> BoardExistsAsync( int id )
        {
            return await _context.Boards.AnyAsync(e => e.BoardId == id);
        }
    }
}