using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class CourseModel
    {
        public int Id { get; set; }

        [Required]
        public int StandardId { get; set; }
        
        [ForeignKey("StandardId")]
        public virtual StandardModel Standard { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        public string? Description { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        // Link to Admin/Instructor who teaches this
        public int? InstructorId { get; set; }
        
        [ForeignKey("InstructorId")]
        //public virtual AdminModel? Instructor { get; set; }
      

        public string? ThumbnailUrl { get; set; }
        
        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ICollection<EnrollmentModel> Enrollments { get; set; } = new List<EnrollmentModel>();
        public virtual ICollection<AssignmentModel> Assignments { get; set; } = new List<AssignmentModel>();
    }
}
