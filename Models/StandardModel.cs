using System.ComponentModel.DataAnnotations;

public class StandardModel
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; }

    [Required]
    public string Code { get; set; }

    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    //public ICollection<Student> Students { get; set; }
    //public ICollection<Material> Materials { get; set; }
}