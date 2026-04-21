using System.ComponentModel.DataAnnotations;
using ExamPro.Web.Models.Domain;

namespace ExamPro.Web.Models.ViewModels;

public class ExamEditViewModel
{
    public Guid? Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(2000)] public string Description { get; set; } = string.Empty;
    [Required] public Guid CategoryId { get; set; }
    [Range(1, 600)] public int DurationMinutes { get; set; } = 30;
    [Range(1, 100)] public int PassingScore { get; set; } = 60;
    [Range(1, 10)] public int AllowedAttempts { get; set; } = 1;
    public bool IsPublished { get; set; } = true;
    public bool ShowResultImmediately { get; set; } = true;
    public bool ShuffleQuestions { get; set; } = true;
    public bool ShuffleAnswers { get; set; } = true;
    public List<Category> AvailableCategories { get; set; } = new();
}

public class QuestionEditViewModel
{
    public Guid? Id { get; set; }
    public Guid ExamId { get; set; }
    [Required, MaxLength(2000)] public string Text { get; set; } = string.Empty;
    public QuestionType QuestionType { get; set; } = QuestionType.SingleChoice;
    [Range(1, 100)] public int Points { get; set; } = 1;
    public string? Explanation { get; set; }
    public List<AnswerEditViewModel> Answers { get; set; } = new() {
        new(), new(), new(), new()
    };
}

public class AnswerEditViewModel
{
    public Guid? Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}
