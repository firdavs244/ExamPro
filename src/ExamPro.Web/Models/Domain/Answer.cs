using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.Domain;

public class Answer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid QuestionId { get; set; }
    public Question? Question { get; set; }

    [Required, MaxLength(1000)] public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderIndex { get; set; }
}
