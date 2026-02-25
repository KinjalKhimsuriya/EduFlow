using EduFlow.Models;
using System.ComponentModel.DataAnnotations;

public class MaterialModel
{
    public int Id { get; set; }

    [Required]
    public string Title { get; set; }

    public string? Description { get; set; }

    [Required]
    public int StandardId { get; set; }
    public StandardModel Standard { get; set; }

    [Required]
    public string Subject { get; set; }

    [Required]
    public string FileType { get; set; }

    [Required]
    public string FileUrl { get; set; }

    [Required]
    public int UploadedBy { get; set; }
    public UserModel User { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}