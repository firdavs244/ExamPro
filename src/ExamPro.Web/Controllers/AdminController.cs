using ExamPro.Web.Data;
using ExamPro.Web.Hubs;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Models.ViewModels;
using ExamPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Controllers;

[Authorize(Policy = "RequireAdmin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IExamService _exam;
    private readonly IHubContext<ExamHub> _hub;
    public AdminController(ApplicationDbContext db, UserManager<ApplicationUser> users, IExamService exam, IHubContext<ExamHub> hub)
    { _db = db; _users = users; _exam = exam; _hub = hub; }

    public async Task<IActionResult> Index()
    {
        var today = DateTime.UtcNow.Date;
        var totalUsers = await _db.Users.CountAsync();
        var totalExams = await _db.Exams.CountAsync();
        var examsToday = await _db.ExamResults.CountAsync(r => r.CompletedAt >= today);
        var avg = await _db.ExamResults.AnyAsync()
            ? Math.Round(await _db.ExamResults.AverageAsync(r => r.Percentage), 2) : 0;
        var active = await _db.ExamSessions.CountAsync(s => s.Status == ExamSessionStatus.Active);
        var violToday = await _db.ViolationLogs.CountAsync(v => v.OccurredAt >= today);

        // Trends (last 30 days)
        var since = today.AddDays(-29);
        var grouped = await _db.ExamResults.AsNoTracking()
            .Where(r => r.CompletedAt >= since)
            .GroupBy(r => r.CompletedAt.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() })
            .ToListAsync();
        var trend = Enumerable.Range(0, 30).Select(i =>
        {
            var d = since.AddDays(i);
            return new ChartPointViewModel
            {
                Label = d.ToString("MM-dd"),
                Value = grouped.FirstOrDefault(x => x.Date == d)?.Count ?? 0
            };
        }).ToList();

        // Score distribution
        var allPct = await _db.ExamResults.AsNoTracking().Select(r => r.Percentage).ToListAsync();
        var buckets = new[] { (0, 20), (20, 40), (40, 60), (60, 80), (80, 100) };
        var scoreDist = buckets.Select(b => new ChartPointViewModel
        {
            Label = $"{b.Item1}-{b.Item2}%",
            Value = allPct.Count(p => p >= b.Item1 && p < b.Item2 + 0.001m && (b.Item2 != 100 || p <= 100))
        }).ToList();

        // Category distribution
        var catDist = await _db.Exams.AsNoTracking()
            .Include(e => e.Category)
            .GroupBy(e => e.Category!.Name)
            .Select(g => new ChartPointViewModel { Label = g.Key, Value = g.Count() })
            .ToListAsync();

        // Active users trend (last 7 days unique users completed)
        var since7 = today.AddDays(-6);
        var uniqByDay = await _db.ExamResults.AsNoTracking()
            .Where(r => r.CompletedAt >= since7)
            .GroupBy(r => r.CompletedAt.Date)
            .Select(g => new { Date = g.Key, Users = g.Select(r => r.UserId).Distinct().Count() })
            .ToListAsync();
        var actTrend = Enumerable.Range(0, 7).Select(i =>
        {
            var d = since7.AddDays(i);
            return new ChartPointViewModel
            {
                Label = d.ToString("ddd"),
                Value = uniqByDay.FirstOrDefault(x => x.Date == d)?.Users ?? 0
            };
        }).ToList();

        var recent = new List<ActivityItemViewModel>();
        var recentResults = await _db.ExamResults.AsNoTracking()
            .Include(r => r.User).Include(r => r.Exam)
            .OrderByDescending(r => r.CompletedAt).Take(5).ToListAsync();
        foreach (var r in recentResults)
            recent.Add(new ActivityItemViewModel
            {
                Type = "result",
                Description = $"{r.User?.FullName} completed {r.Exam?.Title} ({r.Percentage}%)",
                At = r.CompletedAt,
                Icon = "fas fa-check-circle",
                Color = r.IsPassed ? "#10b981" : "#ef4444"
            });
        var recentReg = await _db.Users.AsNoTracking().OrderByDescending(u => u.CreatedAt).Take(3).ToListAsync();
        foreach (var u in recentReg)
            recent.Add(new ActivityItemViewModel
            {
                Type = "register",
                Description = $"{u.FullName} registered",
                At = u.CreatedAt,
                Icon = "fas fa-user-plus",
                Color = "#6366f1"
            });
        recent = recent.OrderByDescending(x => x.At).Take(8).ToList();

        return View(new AdminDashboardViewModel
        {
            TotalUsers = totalUsers,
            TotalExams = totalExams,
            ExamsToday = examsToday,
            AverageScore = avg,
            ActiveSessions = active,
            ViolationsToday = violToday,
            AttemptsTrend = trend,
            ScoreDistribution = scoreDist,
            CategoryDistribution = catDist,
            ActiveUsersTrend = actTrend,
            RecentActivity = recent
        });
    }

    public async Task<IActionResult> Users(string? search)
    {
        var q = _db.Users.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            q = q.Where(u => u.Email!.ToLower().Contains(s) || u.FirstName.ToLower().Contains(s) || u.LastName.ToLower().Contains(s));
        }
        var list = await q.OrderByDescending(u => u.CreatedAt).Take(200).ToListAsync();
        ViewBag.Search = search;
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleUserActive(Guid id)
    {
        var u = await _db.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (u != null) { u.IsActive = !u.IsActive; await _db.SaveChangesAsync(); }
        return RedirectToAction("Users");
    }

    public async Task<IActionResult> Exams()
    {
        var list = await _db.Exams.AsNoTracking()
            .Include(e => e.Category)
            .OrderByDescending(e => e.CreatedAt).ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> EditExam(Guid? id)
    {
        var cats = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        if (id == null)
            return View(new ExamEditViewModel { AvailableCategories = cats });
        var e = await _db.Exams.FirstOrDefaultAsync(x => x.Id == id);
        if (e == null) return NotFound();
        return View(new ExamEditViewModel
        {
            Id = e.Id,
            Title = e.Title,
            Description = e.Description,
            CategoryId = e.CategoryId,
            DurationMinutes = e.DurationMinutes,
            PassingScore = e.PassingScore,
            AllowedAttempts = e.AllowedAttempts,
            IsPublished = e.IsPublished,
            ShowResultImmediately = e.ShowResultImmediately,
            ShuffleQuestions = e.ShuffleQuestions,
            ShuffleAnswers = e.ShuffleAnswers,
            AvailableCategories = cats
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditExam(ExamEditViewModel m)
    {
        if (!ModelState.IsValid)
        {
            m.AvailableCategories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
            return View(m);
        }
        Exam exam;
        if (m.Id.HasValue)
        {
            exam = await _db.Exams.FirstAsync(e => e.Id == m.Id.Value);
        }
        else
        {
            exam = new Exam
            {
                CreatedByUserId = Guid.Parse(_users.GetUserId(User)!),
                CreatedAt = DateTime.UtcNow
            };
            _db.Exams.Add(exam);
        }
        exam.Title = m.Title; exam.Description = m.Description; exam.CategoryId = m.CategoryId;
        exam.DurationMinutes = m.DurationMinutes; exam.PassingScore = m.PassingScore;
        exam.AllowedAttempts = m.AllowedAttempts; exam.IsPublished = m.IsPublished;
        exam.ShowResultImmediately = m.ShowResultImmediately;
        exam.ShuffleQuestions = m.ShuffleQuestions; exam.ShuffleAnswers = m.ShuffleAnswers;
        exam.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return RedirectToAction("Exams");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteExam(Guid id)
    {
        var e = await _db.Exams.FirstOrDefaultAsync(x => x.Id == id);
        if (e != null) { _db.Exams.Remove(e); await _db.SaveChangesAsync(); }
        return RedirectToAction("Exams");
    }

    public async Task<IActionResult> Questions(Guid examId)
    {
        var exam = await _db.Exams.AsNoTracking()
            .Include(e => e.Questions).ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(e => e.Id == examId);
        if (exam == null) return NotFound();
        ViewBag.Exam = exam;
        return View(exam.Questions.OrderBy(q => q.OrderIndex).ToList());
    }

    public async Task<IActionResult> Monitor()
    {
        var sessions = await _db.ExamSessions.AsNoTracking()
            .Include(s => s.Exam).Include(s => s.User)
            .Where(s => s.Status == ExamSessionStatus.Active)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();
        return View(sessions);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TerminateSession(Guid sessionId)
    {
        await _exam.SubmitAsync(sessionId, ExamSessionStatus.Abandoned);
        await _hub.Clients.Group($"session:{sessionId}").SendAsync("ForceSubmit", "Terminated by admin");
        return RedirectToAction("Monitor");
    }

    public async Task<IActionResult> Violations()
    {
        var list = await _db.ViolationLogs.AsNoTracking()
            .Include(v => v.User).Include(v => v.ExamSession)!.ThenInclude(s => s!.Exam)
            .OrderByDescending(v => v.OccurredAt)
            .Take(200)
            .ToListAsync();
        return View(list);
    }

    public async Task<IActionResult> Results(Guid? examId)
    {
        var q = _db.ExamResults.AsNoTracking()
            .Include(r => r.User).Include(r => r.Exam).AsQueryable();
        if (examId.HasValue) q = q.Where(r => r.ExamId == examId.Value);
        var list = await q.OrderByDescending(r => r.CompletedAt).Take(200).ToListAsync();
        ViewBag.Exams = await _db.Exams.AsNoTracking().OrderBy(e => e.Title).ToListAsync();
        ViewBag.SelectedExamId = examId;
        return View(list);
    }
}
