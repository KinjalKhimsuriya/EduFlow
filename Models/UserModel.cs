using System.ComponentModel.DataAnnotations;

namespace EduFlow.Models
{
    public class UserModel
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        public string Password { get; set; }

        [Required]
        public string Role { get; set; } // admin / student

        public string? TenantId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
