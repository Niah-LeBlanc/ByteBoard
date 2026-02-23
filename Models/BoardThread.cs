using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace ByteBoard.Models
{
    public class BoardThread
    {
        [Key]
        public int ThreadId { get; set; }

        [Required(ErrorMessage = "Thread name cannot be empty.")]
        [StringLength(100, MinimumLength = 3)]
        public required string ThreadName { get; set; }

        [Required(ErrorMessage = "Thread description is required.")]
        [StringLength(500, MinimumLength = 10)]
        public required string ThreadDescription { get; set; }

        // ---------- Board relationship (many-to-one) ----------
        [Required]
        public int BoardId { get; set; }
        public virtual Board Board { get; set; } = null!;

        // ---------- Author relationship (Identity User) ----------
        public string? ApplicationUserId { get; set; }
        public virtual ApplicationUser? ApplicationUser { get; set; }

        // ---------- Posts relationship (one-to-many) ----------
        public virtual ICollection<Post> Posts { get; set; } = new List<Post>();

        // ---------- Favorites (many-to-many) ----------
        public virtual ICollection<ApplicationUser> FavoritedBy { get; set; } = new List<ApplicationUser>();

        // ---------- Soft Delete ----------
        public bool IsDeleted { get; set; } = false;
        public DateTimeOffset? DeletedAt { get; set; }

        // ---------- Timestamps ----------
        [Required]
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedAt { get; set; }

        // ---------- Runtime slug (not stored in DB) ----------
        [NotMapped]
        public string Slug
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ThreadName))
                    return string.Empty;

                string slug = ThreadName.ToLower();
                slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
                slug = Regex.Replace(slug, @"\s+", "-");
                return slug;
            }
        }
    }
}
