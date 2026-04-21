using ExamPro.Web.Models.Domain;

namespace ExamPro.Web.Models.ViewModels;

public class QuestionViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public QuestionType QuestionType { get; set; }
    public int Points { get; set; }
    public int OrderIndex { get; set; }
    public string? Explanation { get; set; }
    public List<AnswerOptionViewModel> Options { get; set; } = new();
}

public class AnswerOptionViewModel
{
    public Guid Id { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; } // populated only for review/result
}
