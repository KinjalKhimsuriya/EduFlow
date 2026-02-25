using EduFlow.Models;
using System.ComponentModel.DataAnnotations;

public class NotificationModel
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; }

    [Required]
    public string Message { get; set; }

    public string? Type { get; set; }

    public string? TargetAudience { get; set; }

    public int? StandardId { get; set; }
    public StandardModel Standard { get; set; }

    [Required]
    public int CreatedBy { get; set; }
    public UserModel User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime? ExpiresAt { get; set; }
}