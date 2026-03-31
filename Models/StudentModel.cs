using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace EduFlow.Models
{
    public class StudentModel
    {
        
        public int? Id { get; set; }

        public int? UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual UserModel? User { get; set; }

        [Required(ErrorMessage = "Full Name is required")]
        public string FullName { get; set; }

        [Required(ErrorMessage = "Email Address is required")]
        [EmailAddress(ErrorMessage = "Invalid Email Address")]
        public string Email { get; set; }

        [Required(ErrorMessage = "Mobile Number is required")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Mobile Number must be exactly 10 digits")]
        [StringLength(10)]
        public string MobileNumber { get; set; }

        [Required(ErrorMessage = "Please select a Standard")]
        public int? StandardId { get; set; }

        [ForeignKey("StandardId")]
        public virtual StandardModel? Standard { get; set; }

        [Required(ErrorMessage = "Gender selection is required")]
        public string Gender { get; set; }

        public string? Address { get; set; }

        public string? ProfilePicture { get; set; }

        [NotMapped]
        public string? Password { get; set; } // Temporary field for form submission

        public string? EnrollmentNumber { get; set; } = string.Empty;

        public string? Status { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
