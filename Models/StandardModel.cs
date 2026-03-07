using System.ComponentModel.DataAnnotations;

namespace EduFlow.Models
{
    public class StandardModel
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        public string Code { get; set; }

        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Navigation Properties
        public virtual ICollection<StudentModel> Students { get; set; } = new List<StudentModel>();
        public virtual ICollection<MaterialModel> Materials { get; set; } = new List<MaterialModel>();
    }
}