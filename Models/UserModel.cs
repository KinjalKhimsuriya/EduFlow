using System.ComponentModel.DataAnnotations;

namespace EduFlow.Models
{
    public class UserModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Username { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string PasswordHash { get; set; }

        [Required]
        public string Role { get; set; } // Admin, Student, Teacher

        public bool IsActive { get; set; } = true;

        public string? ResetToken { get; set; }
        
        public DateTime? ResetTokenExpiry { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
