using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.Domain;

public class Exam
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [Required, MaxLength(200)] public string Title { get; set; } = string.Empty;
    [MaxLength(2000)] public string Description { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public Guid CreatedByUserId { get; set; }
    public ApplicationUser? CreatedByUser { get; set; }

    public int DurationMinutes { get; set; } = 30;
    public int TotalQuestions { get; set; }
    public int PassingScore { get; set; } = 60;
    public bool IsActive { get; set; } = true;
    public bool IsPublished { get; set; } = true;
    public int AllowedAttempts { get; set; } = 1;
    public bool ShowResultImmediately { get; set; } = true;
    public bool ShuffleQuestions { get; set; } = true;
    public bool ShuffleAnswers { get; set; } = true;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<ExamSession> Sessions { get; set; } = new List<ExamSession>();
}
