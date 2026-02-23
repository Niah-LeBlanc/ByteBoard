using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ByteBoard.Models
{
    public class PostFile
    {
        [Key]
        public int PostId { get; set; }

        [Required(ErrorMessage = "File name is required.")]
        [StringLength(255, ErrorMessage = "File name cannot exceed 255 characters.")]
        public required string FileName { get; set; }

        [Required(ErrorMessage = "File type is required.")]
        [RegularExpression(@"^[a-zA-Z0-9]+/[a-zA-Z0-9\-\+\.]+$", ErrorMessage = "File type must be a valid MIME type.")]
        public required string FileType { get; set; }

        // Stored as raw bytes (varbinary(max) in SQL) — no Base64 overhead
        // Max 5 MB enforced at the application/service layer, not via attribute
        // (MaxLength on byte[] maps to varbinary length, not a true byte cap in all providers)
        [Required(ErrorMessage = "File content is required.")]
        public required byte[] FileContent { get; set; }

        [ForeignKey("PostId")]
        public virtual required Post Post { get; set; }

        // Actual byte size, now accurate since FileContent is byte[]
        [NotMapped]
        public long FileSize => FileContent?.Length ?? 0;
    }
}
