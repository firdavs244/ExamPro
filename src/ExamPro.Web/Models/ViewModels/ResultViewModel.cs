using ExamPro.Web.Models.Domain;

namespace ExamPro.Web.Models.ViewModels;

public class ResultViewModel
{
    public ExamResult Result { get; set; } = null!;
    public Exam Exam { get; set; } = null!;
    public List<QuestionReviewViewModel> Review { get; set; } = new();
    public bool ShowReview { get; set; }
}

public class QuestionReviewViewModel
{
    public Guid QuestionId { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? Explanation { get; set; }
    public List<AnswerOptionViewModel> Options { get; set; } = new();
    public List<Guid> SelectedAnswerIds { get; set; } = new();
    public bool IsCorrect { get; set; }
}

public class CertificateViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string ExamTitle { get; set; } = string.Empty;
    public decimal Percentage { get; set; }
    public string Grade { get; set; } = string.Empty;
    public DateTime CompletedAt { get; set; }
    public Guid CertificateId { get; set; }
}
