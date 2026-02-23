using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ByteBoard.Data;
using ByteBoard.ViewModels;

namespace ByteBoard.Controllers
{
    public class BoardsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BoardsController> _logger;

        public BoardsController(ApplicationDbContext context, ILogger<BoardsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /boards/
        public async Task<IActionResult> Index()
        {
            try
            {
                var boards = await _context.Boards
                    .Include(b => b.Threads)
                    .OrderBy(b => b.BoardName)
                    .AsNoTracking()
                    .ToListAsync();

                return View(boards);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading boards index");
                return View("Error");
            }
        }

        // GET: /boards/details/{id}/{slug}
        [Route("boards/details/{id:int}/{slug}")]
        public async Task<IActionResult> Board(int id, string slug)
        {
            try
            {
                var board = await _context.Boards
                    .Include(b => b.Threads.OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt))
                        .ThenInclude(t => t.ApplicationUser)
                    .Include(b => b.Threads)
                        .ThenInclude(t => t.Posts)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(b => b.BoardId == id);

                if (board == null)
                {
                    _logger.LogWarning("Board with ID {BoardId} not found", id);
                    return NotFound();
                }

                var allBoards = await _context.Boards
                    .Include(b => b.Threads)
                    .OrderBy(b => b.BoardName)
                    .AsNoTracking()
                    .ToListAsync();

                var viewModel = new BoardViewModel
                {
                    Board = board,
                    AllBoards = allBoards
                };

                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading board details for ID {BoardId}", id);
                return View("Error");
            }
        }
    }
}
