using ExamPro.Web.Models.Domain;

namespace ExamPro.Web.Models.ViewModels;

public class ExamListItemViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string CategoryColor { get; set; } = string.Empty;
    public string CategoryIcon { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int TotalQuestions { get; set; }
    public int PassingScore { get; set; }
    public int AllowedAttempts { get; set; }
    public int AttemptsUsed { get; set; }
    public bool HasPassed { get; set; }
}

public class ExamListViewModel
{
    public List<ExamListItemViewModel> Exams { get; set; } = new();
    public List<Category> Categories { get; set; } = new();
    public Guid? SelectedCategoryId { get; set; }
    public string? Search { get; set; }
}

public class ExamDetailsViewModel
{
    public Exam Exam { get; set; } = null!;
    public int AttemptsUsed { get; set; }
    public bool CanStart { get; set; }
    public string? BlockReason { get; set; }
}

public class TakeExamViewModel
{
    public ExamSession Session { get; set; } = null!;
    public Exam Exam { get; set; } = null!;
    public List<QuestionViewModel> Questions { get; set; } = new();
    public Dictionary<Guid, string> ExistingAnswers { get; set; } = new();
    public int TimeRemainingSeconds { get; set; }
    public string? UserFaceDescriptor { get; set; }
    public double FaceThreshold { get; set; } = 0.55;
    public int MaxViolations { get; set; } = 5;
}
