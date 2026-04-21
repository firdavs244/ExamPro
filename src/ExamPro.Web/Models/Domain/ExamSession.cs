using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.Domain;

public class ExamSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ExamId { get; set; }
    public Exam? Exam { get; set; }

    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? FinishedAt { get; set; }
    public ExamSessionStatus Status { get; set; } = ExamSessionStatus.Active;
    public int TimeRemainingSeconds { get; set; }
    public DateTime? FaceVerifiedAt { get; set; }

    [MaxLength(64)] public string IpAddress { get; set; } = string.Empty;
    [MaxLength(256)] public string BrowserFingerprint { get; set; } = string.Empty;

    public int TabSwitchCount { get; set; }
    public int FocusLossCount { get; set; }
    public int FullscreenExitCount { get; set; }
    public int FaceMissingCount { get; set; }

    public ICollection<UserAnswer> UserAnswers { get; set; } = new List<UserAnswer>();
    public ICollection<ViolationLog> Violations { get; set; } = new List<ViolationLog>();
    public ExamResult? Result { get; set; }
}
