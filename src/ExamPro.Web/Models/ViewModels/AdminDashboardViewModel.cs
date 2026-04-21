using ExamPro.Web.Models.Domain;

namespace ExamPro.Web.Models.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalExams { get; set; }
    public int ExamsToday { get; set; }
    public decimal AverageScore { get; set; }
    public int ActiveSessions { get; set; }
    public int ViolationsToday { get; set; }

    public List<ChartPointViewModel> AttemptsTrend { get; set; } = new();
    public List<ChartPointViewModel> ScoreDistribution { get; set; } = new();
    public List<ChartPointViewModel> CategoryDistribution { get; set; } = new();
    public List<ChartPointViewModel> ActiveUsersTrend { get; set; } = new();

    public List<ActivityItemViewModel> RecentActivity { get; set; } = new();
}

public class ChartPointViewModel
{
    public string Label { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string? Color { get; set; }
}

public class ActivityItemViewModel
{
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime At { get; set; }
    public string Icon { get; set; } = "fas fa-bell";
    public string Color { get; set; } = "#6366f1";
}

public class StudentDashboardViewModel
{
    public string FullName { get; set; } = string.Empty;
    public int TotalExamsTaken { get; set; }
    public decimal AverageScore { get; set; }
    public decimal BestScore { get; set; }
    public int Rank { get; set; }
    public List<ExamResult> RecentResults { get; set; } = new();
    public List<Exam> RecommendedExams { get; set; } = new();
    public List<ChartPointViewModel> PerformanceTrend { get; set; } = new();
    public List<string> Achievements { get; set; } = new();
}
