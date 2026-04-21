using ExamPro.Web.Data;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Services;

public interface IExamService
{
    Task<List<ExamListItemViewModel>> ListAsync(Guid? categoryId, string? search, Guid? userId);
    Task<Exam?> GetWithQuestionsAsync(Guid examId);
    Task<ExamSession> StartSessionAsync(Guid examId, Guid userId, string ip, string fingerprint);
    Task<ExamSession?> GetActiveSessionAsync(Guid examId, Guid userId);
    Task<ExamSession?> GetSessionAsync(Guid sessionId);
    Task SaveAnswerAsync(Guid sessionId, Guid questionId, string selectedAnswerIds, string? textAnswer, bool markedForReview);
    Task<ExamResult> SubmitAsync(Guid sessionId, ExamSessionStatus status = ExamSessionStatus.Completed);
    Task<int> AttemptsCountAsync(Guid examId, Guid userId);
}

public class ExamService : IExamService
{
    private readonly ApplicationDbContext _db;
    private readonly ICacheService _cache;
    public ExamService(ApplicationDbContext db, ICacheService cache) { _db = db; _cache = cache; }

    public async Task<List<ExamListItemViewModel>> ListAsync(Guid? categoryId, string? search, Guid? userId)
    {
        var q = _db.Exams.AsNoTracking()
            .Include(e => e.Category)
            .Where(e => e.IsActive && e.IsPublished);
        if (categoryId.HasValue) q = q.Where(e => e.CategoryId == categoryId.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            q = q.Where(e => e.Title.ToLower().Contains(s) || e.Description.ToLower().Contains(s));
        }

        var list = await q.OrderByDescending(e => e.CreatedAt).ToListAsync();

        var attempts = userId.HasValue
            ? await _db.ExamResults.AsNoTracking()
                .Where(r => r.UserId == userId.Value)
                .GroupBy(r => r.ExamId)
                .Select(g => new { g.Key, Count = g.Count(), MaxPct = g.Max(x => x.Percentage) })
                .ToListAsync()
            : new();

        return list.Select(e =>
        {
            var a = attempts.FirstOrDefault(x => x.Key == e.Id);
            return new ExamListItemViewModel
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                CategoryName = e.Category?.Name ?? "",
                CategoryColor = e.Category?.Color ?? "#6366f1",
                CategoryIcon = e.Category?.IconClass ?? "fas fa-book",
                DurationMinutes = e.DurationMinutes,
                TotalQuestions = e.TotalQuestions,
                PassingScore = e.PassingScore,
                AllowedAttempts = e.AllowedAttempts,
                AttemptsUsed = a?.Count ?? 0,
                HasPassed = a != null && a.MaxPct >= e.PassingScore
            };
        }).ToList();
    }

    public Task<Exam?> GetWithQuestionsAsync(Guid examId) =>
        _db.Exams.Include(e => e.Category)
            .Include(e => e.Questions).ThenInclude(q => q.Answers)
            .FirstOrDefaultAsync(e => e.Id == examId);

    public async Task<ExamSession?> GetActiveSessionAsync(Guid examId, Guid userId) =>
        await _db.ExamSessions.FirstOrDefaultAsync(
            s => s.ExamId == examId && s.UserId == userId && s.Status == ExamSessionStatus.Active);

    public Task<ExamSession?> GetSessionAsync(Guid sessionId) =>
        _db.ExamSessions.Include(s => s.Exam).Include(s => s.User)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

    public Task<int> AttemptsCountAsync(Guid examId, Guid userId) =>
        _db.ExamResults.CountAsync(r => r.ExamId == examId && r.UserId == userId);

    public async Task<ExamSession> StartSessionAsync(Guid examId, Guid userId, string ip, string fingerprint)
    {
        var existing = await GetActiveSessionAsync(examId, userId);
        if (existing != null) return existing;

        var exam = await _db.Exams.FirstAsync(e => e.Id == examId);
        var session = new ExamSession
        {
            ExamId = examId,
            UserId = userId,
            StartedAt = DateTime.UtcNow,
            Status = ExamSessionStatus.Active,
            TimeRemainingSeconds = exam.DurationMinutes * 60,
            IpAddress = ip,
            BrowserFingerprint = fingerprint,
            FaceVerifiedAt = DateTime.UtcNow
        };
        _db.ExamSessions.Add(session);
        await _db.SaveChangesAsync();
        await _cache.SetAsync($"exam:session:{session.Id}:timer", session.TimeRemainingSeconds,
            TimeSpan.FromMinutes(exam.DurationMinutes + 10));
        return session;
    }

    public async Task SaveAnswerAsync(Guid sessionId, Guid questionId, string selectedAnswerIds, string? textAnswer, bool markedForReview)
    {
        var ans = await _db.UserAnswers.FirstOrDefaultAsync(
            a => a.ExamSessionId == sessionId && a.QuestionId == questionId);
        if (ans == null)
        {
            ans = new UserAnswer
            {
                ExamSessionId = sessionId,
                QuestionId = questionId,
                SelectedAnswerIds = selectedAnswerIds,
                TextAnswer = textAnswer,
                IsMarkedForReview = markedForReview
            };
            _db.UserAnswers.Add(ans);
        }
        else
        {
            ans.SelectedAnswerIds = selectedAnswerIds;
            ans.TextAnswer = textAnswer;
            ans.IsMarkedForReview = markedForReview;
            ans.AnsweredAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
    }

    public async Task<ExamResult> SubmitAsync(Guid sessionId, ExamSessionStatus status = ExamSessionStatus.Completed)
    {
        var session = await _db.ExamSessions
            .Include(s => s.Exam).ThenInclude(e => e!.Questions).ThenInclude(q => q.Answers)
            .Include(s => s.UserAnswers)
            .FirstAsync(s => s.Id == sessionId);

        if (session.Status != ExamSessionStatus.Active && session.Result != null)
            return session.Result!;

        session.Status = status;
        session.FinishedAt = DateTime.UtcNow;

        int correct = 0, wrong = 0, skipped = 0;
        decimal score = 0, maxScore = 0;
        var questions = session.Exam!.Questions.ToList();

        foreach (var q in questions)
        {
            maxScore += q.Points;
            var ua = session.UserAnswers.FirstOrDefault(a => a.QuestionId == q.Id);
            if (ua == null || (string.IsNullOrEmpty(ua.SelectedAnswerIds) && string.IsNullOrEmpty(ua.TextAnswer)))
            {
                skipped++;
                continue;
            }

            bool isCorrect = false;
            if (q.QuestionType == QuestionType.ShortAnswer)
            {
                var correctText = q.Answers.FirstOrDefault(a => a.IsCorrect)?.Text?.Trim();
                isCorrect = !string.IsNullOrEmpty(correctText) &&
                    string.Equals(ua.TextAnswer?.Trim(), correctText, StringComparison.OrdinalIgnoreCase);
            }
            else
            {
                var selected = ua.SelectedAnswerIds.Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
                    .Where(g => g != Guid.Empty).ToHashSet();
                var correctIds = q.Answers.Where(a => a.IsCorrect).Select(a => a.Id).ToHashSet();
                isCorrect = selected.SetEquals(correctIds);
            }

            ua.IsCorrect = isCorrect;
            if (isCorrect) { correct++; score += q.Points; } else wrong++;
        }

        var pct = maxScore > 0 ? Math.Round(score / maxScore * 100, 2) : 0;
        var result = new ExamResult
        {
            ExamSessionId = session.Id,
            UserId = session.UserId,
            ExamId = session.ExamId,
            Score = score,
            Percentage = pct,
            IsPassed = pct >= session.Exam!.PassingScore,
            TotalQuestions = questions.Count,
            CorrectAnswers = correct,
            WrongAnswers = wrong,
            SkippedAnswers = skipped,
            TimeTakenSeconds = (int)(DateTime.UtcNow - session.StartedAt).TotalSeconds,
            CompletedAt = DateTime.UtcNow
        };
        _db.ExamResults.Add(result);
        await _db.SaveChangesAsync();
        await _cache.RemoveAsync($"exam:session:{session.Id}:timer");
        return result;
    }
}
