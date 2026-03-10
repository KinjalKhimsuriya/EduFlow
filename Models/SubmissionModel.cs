using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class SubmissionModel
    {
        public int? Id { get; set; }

        [Required]
        public int AssignmentId { get; set; }
        
        [ForeignKey("AssignmentId")]
        public virtual AssignmentModel? Assignment { get; set; }

        [Required]
        public int StudentId { get; set; }
        
        [ForeignKey("StudentId")]
        public virtual StudentModel? Student { get; set; }

        [Required]
        public string FileUrl { get; set; } = string.Empty;

        public string? Feedback { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal Score { get; set; }

        public string? Grade { get; set; } // A, B, C etc.

        public DateTime SubmittedAt { get; set; } = DateTime.Now;
        
        public bool IsGraded { get; set; } = false;
    }
}
