using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.Domain;

public class Question
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExamId { get; set; }
    public Exam? Exam { get; set; }

    [Required, MaxLength(2000)] public string Text { get; set; } = string.Empty;
    [MaxLength(500)] public string? ImagePath { get; set; }
    public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;
    public int Points { get; set; } = 1;
    public int OrderIndex { get; set; }
    [MaxLength(2000)] public string? Explanation { get; set; }

    public ICollection<Answer> Answers { get; set; } = new List<Answer>();
}
