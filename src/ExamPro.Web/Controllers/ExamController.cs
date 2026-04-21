using ExamPro.Web.Data;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Models.ViewModels;
using ExamPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Controllers;

[Authorize]
public class ExamController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IExamService _exam;
    private readonly IViolationService _viol;
    private readonly ExamSettings _settings;
    public ExamController(ApplicationDbContext db, UserManager<ApplicationUser> users, IExamService exam, IViolationService viol, Microsoft.Extensions.Options.IOptions<ExamSettings> settings)
    { _db = db; _users = users; _exam = exam; _viol = viol; _settings = settings.Value; }

    public async Task<IActionResult> Index(Guid? categoryId, string? search)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var vm = new ExamListViewModel
        {
            Exams = await _exam.ListAsync(categoryId, search, uid),
            Categories = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            SelectedCategoryId = categoryId,
            Search = search
        };
        return View(vm);
    }

    public async Task<IActionResult> Details(Guid id)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var exam = await _db.Exams.AsNoTracking()
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (exam == null) return NotFound();
        var attempts = await _exam.AttemptsCountAsync(id, uid);
        var vm = new ExamDetailsViewModel
        {
            Exam = exam,
            AttemptsUsed = attempts,
            CanStart = attempts < exam.AllowedAttempts && exam.IsActive && exam.IsPublished
        };
        if (!vm.CanStart) vm.BlockReason = attempts >= exam.AllowedAttempts
            ? "You have used all attempts / Barcha urinishlar tugagan."
            : "Exam not available / Test mavjud emas.";
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(Guid id)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
        var fp = Request.Headers["User-Agent"].ToString();

        var attempts = await _exam.AttemptsCountAsync(id, uid);
        var exam = await _db.Exams.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (exam == null) return NotFound();
        if (attempts >= exam.AllowedAttempts)
        {
            TempData["Error"] = "No attempts left.";
            return RedirectToAction("Details", new { id });
        }
        var session = await _exam.StartSessionAsync(id, uid, ip, fp);
        return RedirectToAction("Take", new { sessionId = session.Id });
    }

    public async Task<IActionResult> Take(Guid sessionId)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var session = await _db.ExamSessions
            .Include(s => s.User)
            .Include(s => s.Exam)!.ThenInclude(e => e!.Questions).ThenInclude(q => q.Answers)
            .Include(s => s.UserAnswers)
            .FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session == null || session.UserId != uid) return NotFound();
        if (session.Status != ExamSessionStatus.Active)
            return RedirectToAction("Result", new { sessionId });

        var rng = new Random(session.Id.GetHashCode());
        var questions = session.Exam!.Questions.OrderBy(q => q.OrderIndex).ToList();
        if (session.Exam.ShuffleQuestions) questions = questions.OrderBy(_ => rng.Next()).ToList();

        var qvms = questions.Select(q =>
        {
            var opts = q.Answers.OrderBy(a => a.OrderIndex).ToList();
            if (session.Exam.ShuffleAnswers) opts = opts.OrderBy(_ => rng.Next()).ToList();
            return new QuestionViewModel
            {
                Id = q.Id,
                Text = q.Text,
                ImagePath = q.ImagePath,
                QuestionType = q.QuestionType,
                Points = q.Points,
                OrderIndex = q.OrderIndex,
                Explanation = q.Explanation,
                Options = opts.Select(o => new AnswerOptionViewModel { Id = o.Id, Text = o.Text }).ToList()
            };
        }).ToList();

        var existing = session.UserAnswers.ToDictionary(a => a.QuestionId, a => a.SelectedAnswerIds ?? "");

        var remain = (int)Math.Max(0,
            (session.StartedAt.AddMinutes(session.Exam.DurationMinutes) - DateTime.UtcNow).TotalSeconds);

        return View(new TakeExamViewModel
        {
            Session = session,
            Exam = session.Exam,
            Questions = qvms,
            ExistingAnswers = existing,
            TimeRemainingSeconds = remain,
            UserFaceDescriptor = session.User?.FaceDescriptorData,
            FaceThreshold = _settings.FaceDistanceThreshold,
            MaxViolations = _settings.MaxViolationsAllowed
        });
    }

    [HttpPost]
    public async Task<IActionResult> SaveAnswer([FromBody] SaveAnswerDto dto)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var session = await _db.ExamSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == dto.SessionId);
        if (session == null || session.UserId != uid) return Forbid();
        if (session.Status != ExamSessionStatus.Active) return BadRequest(new { error = "Session not active" });
        await _exam.SaveAnswerAsync(dto.SessionId, dto.QuestionId, dto.SelectedAnswerIds ?? "", dto.TextAnswer, dto.MarkedForReview);
        return Ok(new { ok = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(Guid sessionId)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var session = await _db.ExamSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session == null || session.UserId != uid) return NotFound();
        await _exam.SubmitAsync(sessionId);
        return RedirectToAction("Result", new { sessionId });
    }

    public async Task<IActionResult> Result(Guid sessionId)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var session = await _db.ExamSessions
            .Include(s => s.Exam)!.ThenInclude(e => e!.Questions).ThenInclude(q => q.Answers)
            .Include(s => s.UserAnswers)
            .Include(s => s.Result)
            .FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session == null || session.UserId != uid) return NotFound();
        if (session.Result == null) return RedirectToAction("Take", new { sessionId });

        var review = session.Exam!.Questions.OrderBy(q => q.OrderIndex).Select(q =>
        {
            var ua = session.UserAnswers.FirstOrDefault(a => a.QuestionId == q.Id);
            var selected = (ua?.SelectedAnswerIds ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty).Where(g => g != Guid.Empty).ToList();
            return new QuestionReviewViewModel
            {
                QuestionId = q.Id,
                Text = q.Text,
                Explanation = q.Explanation,
                Options = q.Answers.OrderBy(a => a.OrderIndex).Select(a => new AnswerOptionViewModel
                { Id = a.Id, Text = a.Text, IsCorrect = a.IsCorrect }).ToList(),
                SelectedAnswerIds = selected,
                IsCorrect = ua?.IsCorrect ?? false
            };
        }).ToList();

        return View(new ResultViewModel
        {
            Result = session.Result,
            Exam = session.Exam,
            Review = review,
            ShowReview = session.Exam.ShowResultImmediately
        });
    }

    public async Task<IActionResult> Certificate(Guid sessionId)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var session = await _db.ExamSessions
            .Include(s => s.Exam).Include(s => s.User).Include(s => s.Result)
            .FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session == null || session.UserId != uid || session.Result == null || !session.Result.IsPassed)
            return NotFound();
        var vm = new CertificateViewModel
        {
            FullName = session.User!.FullName,
            ExamTitle = session.Exam!.Title,
            Percentage = session.Result.Percentage,
            Grade = session.Result.Grade,
            CompletedAt = session.Result.CompletedAt,
            CertificateId = session.Result.Id
        };
        return View(vm);
    }

    public class SaveAnswerDto
    {
        public Guid SessionId { get; set; }
        public Guid QuestionId { get; set; }
        public string? SelectedAnswerIds { get; set; }
        public string? TextAnswer { get; set; }
        public bool MarkedForReview { get; set; }
    }
}
