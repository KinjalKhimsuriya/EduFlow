using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class ResultModel
    {
        public int? Id { get; set; }

        [Required]
        public int ExamId { get; set; }
        
        [ForeignKey("ExamId")]
        public virtual ExamModel? Exam { get; set; }

        [Required]
        public int StudentId { get; set; }
        
        [ForeignKey("StudentId")]
        public virtual StudentModel? Student { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal MarksObtained { get; set; }

        public string? Grade { get; set; } // A+, B, etc.

        public string? Remarks { get; set; } = string.Empty;
        
        public DateTime ResultDate { get; set; } = DateTime.Now;
    }
}
