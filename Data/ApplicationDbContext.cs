using ByteBoard.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ByteBoard.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // -------------------- DbSets --------------------
        public DbSet<Post> Posts { get; set; } = default!;
        public DbSet<BoardThread> Threads { get; set; } = default!;
        public DbSet<PostFile> Files { get; set; } = default!;
        public DbSet<Board> Boards { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // -------------------- User → Posts (one-to-many) --------------------
            builder.Entity<Post>()
                .HasOne(p => p.ApplicationUser)
                .WithMany(u => u.UserPosts)
                .HasForeignKey(p => p.ApplicationUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // -------------------- User → Threads (one-to-many) --------------------
            builder.Entity<BoardThread>()
                .HasOne(t => t.ApplicationUser)
                .WithMany(u => u.UserThreads)
                .HasForeignKey(t => t.ApplicationUserId)
                .OnDelete(DeleteBehavior.SetNull);

            // -------------------- Post Favorites (many-to-many) --------------------
            builder.Entity<ApplicationUser>()
                .HasMany(u => u.FavoritePosts)
                .WithMany(p => p.FavoritedBy)
                .UsingEntity(j => j.ToTable("UserFavoritePosts"));

            // -------------------- Thread Favorites (many-to-many) --------------------
            builder.Entity<ApplicationUser>()
                .HasMany(u => u.FavoriteThreads)
                .WithMany(t => t.FavoritedBy)
                .UsingEntity(j => j.ToTable("UserFavoriteThreads"));

            // -------------------- Post → File (one-to-one) --------------------
            builder.Entity<Post>()
                .HasOne(p => p.File)
                .WithOne(f => f.Post)
                .HasForeignKey<PostFile>(f => f.PostId)
                .OnDelete(DeleteBehavior.Cascade);

            // -------------------- Thread → Posts (one-to-many) --------------------
            builder.Entity<BoardThread>()
                .HasMany(t => t.Posts)
                .WithOne(p => p.Thread)
                .HasForeignKey(p => p.ThreadId)
                .OnDelete(DeleteBehavior.Cascade);

            // -------------------- Board → Threads (one-to-many) --------------------
            builder.Entity<Board>()
                .HasMany(b => b.Threads)
                .WithOne(t => t.Board)
                .HasForeignKey(t => t.BoardId)
                .OnDelete(DeleteBehavior.Cascade);

            // -------------------- Indexes --------------------

            // Unique board slug
            builder.Entity<Board>()
                .HasIndex(b => b.Slug)
                .IsUnique();

            // FK indexes for query performance
            builder.Entity<Post>()
                .HasIndex(p => p.ThreadId);

            builder.Entity<Post>()
                .HasIndex(p => p.ApplicationUserId);

            builder.Entity<BoardThread>()
                .HasIndex(t => t.BoardId);

            builder.Entity<BoardThread>()
                .HasIndex(t => t.ApplicationUserId);

            // -------------------- Check Constraints --------------------

            // Enforce minimum PostContent length at the DB level
            builder.Entity<Post>()
                .ToTable(t => t.HasCheckConstraint("CK_Post_ContentMinLength", "LEN(PostContent) >= 10"));
        }
    }
}
