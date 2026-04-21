using ExamPro.Web.Data;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public DashboardController(ApplicationDbContext db, UserManager<ApplicationUser> users) { _db = db; _users = users; }

    public async Task<IActionResult> Index()
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var user = await _db.Users.FirstAsync(u => u.Id == uid);

        var results = await _db.ExamResults.AsNoTracking()
            .Include(r => r.Exam)
            .Where(r => r.UserId == uid)
            .OrderByDescending(r => r.CompletedAt)
            .ToListAsync();

        var avg = results.Count > 0 ? Math.Round(results.Average(r => r.Percentage), 2) : 0;
        var best = results.Count > 0 ? results.Max(r => r.Percentage) : 0;

        // Rank: count of users with higher avg pct
        var allAverages = await _db.ExamResults.AsNoTracking()
            .GroupBy(r => r.UserId)
            .Select(g => new { Uid = g.Key, Avg = g.Average(r => r.Percentage) })
            .ToListAsync();
        var myAvg = allAverages.FirstOrDefault(a => a.Uid == uid)?.Avg ?? 0;
        var rank = allAverages.Count(a => a.Avg > myAvg) + 1;

        var recommended = await _db.Exams.AsNoTracking()
            .Include(e => e.Category)
            .Where(e => e.IsPublished && e.IsActive)
            .OrderByDescending(e => e.CreatedAt)
            .Take(4).ToListAsync();

        var trend = results.Take(7).Reverse()
            .Select(r => new ChartPointViewModel { Label = r.Exam!.Title, Value = r.Percentage })
            .ToList();

        var achievements = new List<string>();
        if (results.Any()) achievements.Add("First Exam");
        if (results.Any(r => r.Percentage == 100)) achievements.Add("Perfect Score");
        if (results.Count >= 10) achievements.Add("Consistent");
        if (results.Any(r => r.TimeTakenSeconds < r.Exam!.DurationMinutes * 30)) achievements.Add("Speed Demon");

        var vm = new StudentDashboardViewModel
        {
            FullName = user.FullName,
            TotalExamsTaken = results.Count,
            AverageScore = avg,
            BestScore = best,
            Rank = rank,
            RecentResults = results.Take(5).ToList(),
            RecommendedExams = recommended,
            PerformanceTrend = trend,
            Achievements = achievements
        };
        return View(vm);
    }
}
