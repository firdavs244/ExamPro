using ExamPro.Web.Data;
using ExamPro.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Services;

public interface IViolationService
{
    Task<(ViolationLog log, int totalCount, int limit)> LogAsync(Guid sessionId, Guid userId, ViolationType type, string? data = null);
    Task<bool> ShouldAutoTerminateAsync(Guid sessionId);
    Task<List<ViolationLog>> ListBySessionAsync(Guid sessionId);
    int MaxAllowed { get; }
}

public class ViolationService : IViolationService
{
    private readonly ApplicationDbContext _db;
    private readonly ExamSettings _s;
    public ViolationService(ApplicationDbContext db, Microsoft.Extensions.Options.IOptions<ExamSettings> s)
    { _db = db; _s = s.Value; }

    public int MaxAllowed => _s.MaxViolationsAllowed;

    public async Task<(ViolationLog log, int totalCount, int limit)> LogAsync(Guid sessionId, Guid userId, ViolationType type, string? data = null)
    {
        var log = new ViolationLog { ExamSessionId = sessionId, UserId = userId, ViolationType = type, AdditionalData = data };
        _db.ViolationLogs.Add(log);

        var session = await _db.ExamSessions.FirstOrDefaultAsync(s => s.Id == sessionId);
        if (session != null)
        {
            switch (type)
            {
                case ViolationType.TabSwitch:
                case ViolationType.FocusLoss:
                    session.TabSwitchCount++;
                    break;
                case ViolationType.FullscreenExit:
                    session.FullscreenExitCount++;
                    break;
                case ViolationType.FaceNotDetected:
                case ViolationType.MultipleFaces:
                    session.FaceMissingCount++;
                    break;
            }
        }
        await _db.SaveChangesAsync();

        var total = (session?.TabSwitchCount ?? 0) + (session?.FullscreenExitCount ?? 0) + (session?.FaceMissingCount ?? 0);
        return (log, total, _s.MaxViolationsAllowed);
    }

    public async Task<bool> ShouldAutoTerminateAsync(Guid sessionId)
    {
        var s = await _db.ExamSessions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == sessionId);
        if (s == null) return false;
        var total = s.TabSwitchCount + s.FullscreenExitCount + s.FaceMissingCount;
        return total >= _s.MaxViolationsAllowed;
    }

    public Task<List<ViolationLog>> ListBySessionAsync(Guid sessionId) =>
        _db.ViolationLogs.AsNoTracking().Where(v => v.ExamSessionId == sessionId)
            .OrderByDescending(v => v.OccurredAt).ToListAsync();
}
