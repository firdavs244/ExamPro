using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.Domain;

public class Category
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(100)] public string Name { get; set; } = string.Empty;
    [MaxLength(500)] public string Description { get; set; } = string.Empty;
    [MaxLength(50)] public string IconClass { get; set; } = "fas fa-book";
    [MaxLength(20)] public string Color { get; set; } = "#6366f1";
    public ICollection<Exam> Exams { get; set; } = new List<Exam>();
}
