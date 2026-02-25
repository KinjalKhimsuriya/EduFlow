using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class EnrollmentModel
    {
        public int Id { get; set; }

        [Required]
        public int StudentId { get; set; }
        
        [ForeignKey("StudentId")]
        public virtual StudentModel Student { get; set; }

        [Required]
        public int CourseId { get; set; }
        
        [ForeignKey("CourseId")]
        public virtual CourseModel Course { get; set; }

        public DateTime EnrollmentDate { get; set; } = DateTime.Now;

        public int ProgressPercentage { get; set; } = 0; // 0 to 100

        public string Status { get; set; } = "Active"; // Active, Completed, Dropped
    }
}
