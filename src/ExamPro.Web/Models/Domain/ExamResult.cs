namespace ExamPro.Web.Models.Domain;

public class ExamResult
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExamSessionId { get; set; }
    public ExamSession? ExamSession { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public Guid ExamId { get; set; }
    public Exam? Exam { get; set; }

    public decimal Score { get; set; }
    public decimal Percentage { get; set; }
    public bool IsPassed { get; set; }
    public int TotalQuestions { get; set; }
    public int CorrectAnswers { get; set; }
    public int WrongAnswers { get; set; }
    public int SkippedAnswers { get; set; }
    public int TimeTakenSeconds { get; set; }
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;

    public string Grade =>
        Percentage >= 90 ? "A" :
        Percentage >= 80 ? "B" :
        Percentage >= 70 ? "C" :
        Percentage >= 60 ? "D" : "F";
}
