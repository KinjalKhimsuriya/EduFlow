using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EduFlow.Models
{
    public class AdminModel
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }
        
        [ForeignKey("UserId")]
        public virtual UserModel User { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; }

        public string? Designation { get; set; }
        
        public string? Department { get; set; }

        public string? ProfilePicture { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
