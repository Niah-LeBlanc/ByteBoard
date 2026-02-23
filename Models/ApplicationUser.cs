using Microsoft.AspNetCore.Identity;

namespace ByteBoard.Models
{
    public class ApplicationUser : IdentityUser
    {
        // Navigation properties
        public virtual ICollection<Post> UserPosts { get; set; } = new List<Post>();
        public virtual ICollection<BoardThread> UserThreads { get; set; } = new List<BoardThread>();

        // ---------- Favorites (many-to-many) ----------
        public virtual ICollection<Post> FavoritePosts { get; set; } = new List<Post>();
        public virtual ICollection<BoardThread> FavoriteThreads { get; set; } = new List<BoardThread>();
    }
}
