using ByteBoard.Models;

namespace ByteBoard.ViewModels
{
    public class ThreadViewModel
    {
        public BoardThread Thread { get; set; } = null!;
        public IEnumerable<Board> AllBoards { get; set; } = new List<Board>();
    }
}
