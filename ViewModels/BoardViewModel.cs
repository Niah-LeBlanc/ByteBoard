using ByteBoard.Models;

namespace ByteBoard.ViewModels
{
    public class BoardViewModel
    {
        public Board Board { get; set; } = null!;
        public IEnumerable<Board> AllBoards { get; set; } = new List<Board>();
    }
}
