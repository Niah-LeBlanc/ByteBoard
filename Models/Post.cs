using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ByteBoard.Models
{
    public class Post
    {
        [Key]
        public int PostId { get; set; }

        [Required]
        [StringLength(150)]
        public required string PostTitle { get; set; }

        [Required]
        [MaxLength(10_000)]
        // Note: MinLength(10) is enforced at the DB level via a check constraint in ApplicationDbContext
        public required string PostContent { get; set; }

        // ---------- Thread relationship (many-to-one) ----------
        [Required]
        public int ThreadId { get; set; }
        public virtual BoardThread Thread { get; set; } = null!;

        // ---------- Author relationship (Identity User) ----------
        public string? ApplicationUserId { get; set; }
        public virtual ApplicationUser? ApplicationUser { get; set; }

        // ---------- Favorites (many-to-many) ----------
        public virtual ICollection<ApplicationUser> FavoritedBy { get; set; } = new List<ApplicationUser>();

        // ---------- One-to-one File relationship ----------
        public virtual PostFile? File { get; set; }

        // ---------- Soft Delete ----------
        public bool IsDeleted { get; set; } = false;
        public DateTimeOffset? DeletedAt { get; set; }

        // ---------- Timestamps ----------
        [Required]
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedAt { get; set; }
    }
}
