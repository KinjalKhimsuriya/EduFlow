using EduFlow.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
public class StudentModel
{
    public int Id { get; set; }

    [Required]
    public int UserId { get; set; }
    public UserModel User { get; set; }

    [Required]
    public string FullName { get; set; }

    [Required]
    public string Email { get; set; }

    [Required]
    public string MobileNumber { get; set; }

    [Required]
    public int StandardId { get; set; }
    public StandardModel Standard { get; set; }

    [Required]
    public string Gender { get; set; }

    public string? Address { get; set; }

    public string? ProfilePicture { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}