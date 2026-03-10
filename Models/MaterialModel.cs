using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class MaterialModel
    {
        public int? Id { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public int StandardId { get; set; }

        [ForeignKey("StandardId")]
        public virtual StandardModel? Standard { get; set; }

        [Required]
        public string Subject { get; set; } = string.Empty;

        public string? FileType { get; set; }

        public string? FileUrl { get; set; }

        public int? UploadedBy { get; set; }

        [ForeignKey("UploadedBy")]
        public virtual UserModel? User { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}