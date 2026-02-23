using ByteBoard.Models;

namespace ByteBoard.ViewModels
{
    public class PostViewModel
    {
        public Post Post { get; set; } = null!;
        public IEnumerable<Board> AllBoards { get; set; } = new List<Board>();
    }
}
