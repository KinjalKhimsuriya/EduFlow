using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class ExamModel
    {
        public int? Id { get; set; }

        [Required]
        public int CourseId { get; set; }
        
        [ForeignKey("CourseId")]
        public virtual CourseModel? Course { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public int MaxMarks { get; set; }

        [Required]
        public string ExamType { get; set; } = "Written"; // Mid-term, Final, Quiz
    }
}
