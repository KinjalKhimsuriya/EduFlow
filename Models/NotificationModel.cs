using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class NotificationModel
    {
        public int Id { get; set; }

        [Required]
        public string Title { get; set; }

        [Required]
        public string Message { get; set; }

        public string? Type { get; set; }

        public string? TargetAudience { get; set; }

        public int? StandardId { get; set; }

        [ForeignKey("StandardId")]
        public virtual StandardModel? Standard { get; set; }

        [Required]
        public int CreatedBy { get; set; }

        [ForeignKey("CreatedBy")]
        public virtual UserModel User { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? ExpiresAt { get; set; }

        public bool IsRead { get; set; } = false;
    }
}