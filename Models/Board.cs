using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;

namespace ByteBoard.Models
{
    public class Board
    {
        [Key]
        public int BoardId { get; set; }

        private string _boardName = string.Empty;

        // ---------- Board Name ----------
        [Required]
        [StringLength(100, MinimumLength = 1)]
        public string BoardName
        {
            get => _boardName;
            set
            {
                _boardName = value;
                Slug = GenerateSlug(value); // auto-generate slug whenever name changes
            }
        }

        // ---------- Board Description ----------
        [Required]
        [StringLength(500, MinimumLength = 10)]
        public required string BoardDescription { get; set; }

        // ---------- Board Slug (auto-generated, up to 50 chars for readability) ----------
        [Required]
        [StringLength(50)]
        [RegularExpression(@"^[a-z0-9\-]+$")]
        public string Slug { get; private set; } = string.Empty;

        // ---------- Soft Delete ----------
        public bool IsDeleted { get; set; } = false;
        public DateTimeOffset? DeletedAt { get; set; }

        // ---------- Timestamps ----------
        [Required]
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? UpdatedAt { get; set; }

        // ---------- Navigation: Board → Threads ----------
        public virtual ICollection<BoardThread> Threads { get; set; } = new List<BoardThread>();

        // ---------- Private helper for slug generation ----------
        private string GenerateSlug(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return string.Empty;

            string slug = name.ToLower();

            // Symbol substitutions
            slug = slug.Replace("#", "sharp")
                       .Replace("%", "percent")
                       .Replace("&", "and")
                       .Replace("+", "plus")
                       .Replace("@", "at");

            // Replace spaces/underscores with hyphens
            slug = Regex.Replace(slug, @"[\s_]+", "-");

            // Remove anything that is not a-z, 0-9, or hyphen
            slug = Regex.Replace(slug, @"[^a-z0-9\-]", "");

            // Trim leading/trailing hyphens
            slug = slug.Trim('-');

            // Truncate to 50 chars
            return slug.Length > 50 ? slug.Substring(0, 50).TrimEnd('-') : slug;
        }
    }
}
