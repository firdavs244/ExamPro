namespace ExamPro.Web.Models.Domain;

public class UserAnswer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExamSessionId { get; set; }
    public ExamSession? ExamSession { get; set; }

    public Guid QuestionId { get; set; }
    public Question? Question { get; set; }

    /// <summary>Comma-separated Answer.Id values (or short text for ShortAnswer).</summary>
    public string SelectedAnswerIds { get; set; } = string.Empty;

    public string? TextAnswer { get; set; }
    public bool IsCorrect { get; set; }
    public bool IsMarkedForReview { get; set; }
    public DateTime AnsweredAt { get; set; } = DateTime.UtcNow;
}
