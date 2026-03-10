using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class AssignmentModel
    {
        public int? Id { get; set; }

        [Required]
        public int CourseId { get; set; }
        
        [ForeignKey("CourseId")]
        public virtual CourseModel? Course { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? FileUrl { get; set; } // Template or instructions

        public int MaxScore { get; set; } = 100;

        public DateTime DueDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public virtual ICollection<SubmissionModel>? Submissions { get; set; } = new List<SubmissionModel>();
    }
}
