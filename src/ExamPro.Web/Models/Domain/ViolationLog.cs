namespace ExamPro.Web.Models.Domain;

public class ViolationLog
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExamSessionId { get; set; }
    public ExamSession? ExamSession { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public ViolationType ViolationType { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public string? AdditionalData { get; set; }
}
