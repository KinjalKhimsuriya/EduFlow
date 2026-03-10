using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class AttendanceModel
    {
        public int? Id { get; set; }

        [Required]
        public int StudentId { get; set; }
        
        [ForeignKey("StudentId")]
        public virtual StudentModel? Student { get; set; }

        [Required]
        public DateTime Date { get; set; }

        [Required]
        public string Status { get; set; } = "P"; // P (Present), A (Absent), L (Late)

        public string? Remarks { get; set; }
    }
}
