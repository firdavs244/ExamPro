using System.Security.Claims;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ExamPro.Web.Hubs;

[Authorize]
public class ExamHub : Hub
{
    private readonly IExamService _exam;
    private readonly IViolationService _viol;
    private readonly ICacheService _cache;
    private readonly ILogger<ExamHub> _log;

    public ExamHub(IExamService exam, IViolationService viol, ICacheService cache, ILogger<ExamHub> log)
    { _exam = exam; _viol = viol; _cache = cache; _log = log; }

    private Guid UserId => Guid.TryParse(Context.UserIdentifier ??
        Context.User?.FindFirstValue(ClaimTypes.NameIdentifier), out var g) ? g : Guid.Empty;

    public async Task JoinExamSession(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"session:{sessionId}");
        if (Guid.TryParse(sessionId, out var sid))
        {
            var s = await _exam.GetSessionAsync(sid);
            if (s != null)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"exam:{s.ExamId}:students");
                await Clients.Caller.SendAsync("LimitInfo", new
                {
                    limit = _viol.MaxAllowed,
                    current = s.TabSwitchCount + s.FullscreenExitCount + s.FaceMissingCount
                });
                await Clients.Group($"exam:{s.ExamId}:admin").SendAsync("StudentJoined", new
                {
                    sessionId,
                    userId = s.UserId,
                    examTitle = s.Exam?.Title,
                    name = s.User?.FullName
                });
            }
        }
    }

    public async Task UpdateProgress(string sessionId, int questionIndex, int answersCount = 0)
    {
        if (!Guid.TryParse(sessionId, out var sid)) return;
        var s = await _exam.GetSessionAsync(sid);
        if (s == null) return;
        await Clients.Group($"exam:{s.ExamId}:admin").SendAsync("ProgressUpdated",
            new { sessionId, userId = s.UserId, questionIndex, answersCount });
    }

    public async Task<object> ReportViolation(string sessionId, string violationType, string? data)
    {
        if (!Guid.TryParse(sessionId, out var sid)) return new { ok = false };
        if (!Enum.TryParse<ViolationType>(violationType, true, out var vt)) return new { ok = false, error = "unknown type" };
        var s = await _exam.GetSessionAsync(sid);
        if (s == null) return new { ok = false };
        var (log, total, limit) = await _viol.LogAsync(sid, s.UserId, vt, data);
        await Clients.Group($"exam:{s.ExamId}:admin").SendAsync("ViolationDetected",
            new { sessionId, userId = s.UserId, violationType = vt.ToString(), at = log.OccurredAt, total, limit });
        if (total >= limit)
        {
            await Clients.Caller.SendAsync("ForceSubmit", $"Buzilishlar limiti oshib ketdi ({total}/{limit}). Test avtomatik tugatildi.");
            await _exam.SubmitAsync(sid, ExamSessionStatus.Violated);
        }
        return new { ok = true, total, limit, type = vt.ToString() };
    }

    public async Task<int> SyncTimer(string sessionId, int? clientRemaining = null)
    {
        if (!Guid.TryParse(sessionId, out var sid)) return 0;
        var key = $"exam:session:{sessionId}:timer";
        var v = await _cache.Db.StringGetAsync(key);
        if (v.IsNullOrEmpty)
        {
            var s = await _exam.GetSessionAsync(sid);
            if (s == null) return 0;
            var remain = (int)Math.Max(0,
                (s.StartedAt.AddMinutes(s.Exam!.DurationMinutes) - DateTime.UtcNow).TotalSeconds);
            await _cache.SetAsync(key, remain, TimeSpan.FromMinutes(s.Exam.DurationMinutes + 10));
            return remain;
        }
        return (int)v;
    }

    public async Task SubmitExam(string sessionId)
    {
        if (!Guid.TryParse(sessionId, out var sid)) return;
        var s = await _exam.GetSessionAsync(sid);
        if (s == null) return;
        var r = await _exam.SubmitAsync(sid);
        await Clients.Group($"exam:{s.ExamId}:admin").SendAsync("ExamCompleted",
            new { sessionId, userId = s.UserId, score = r.Percentage });
        await Clients.Caller.SendAsync("Submitted", new { resultId = r.Id });
    }

    [Authorize(Policy = "RequireAdmin")]
    public Task AdminMonitor(string examId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, $"exam:{examId}:admin");
}
