using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class ExamModel
    {
        public int Id { get; set; }

        [Required]
        public int CourseId { get; set; }
        
        [ForeignKey("CourseId")]
        public virtual CourseModel Course { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; }

        public DateTime Date { get; set; }

        public int MaxMarks { get; set; }

        public string ExamType { get; set; } // Mid-term, Final, Quiz
    }
}
