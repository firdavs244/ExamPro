using System.Text.Json;
using ExamPro.Web.Data;
using ExamPro.Web.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Services;

public interface IFaceService
{
    Task<bool> RegisterDescriptorAsync(Guid userId, string descriptorJson);
    Task<bool> VerifyDescriptorAsync(Guid userId, string descriptorJson, double threshold = 0.55);
    Task<ApplicationUser?> FindUserByFaceAsync(string descriptorJson, double threshold = 0.55);
    double Distance(float[] a, float[] b);
}

public class FaceService : IFaceService
{
    private readonly ApplicationDbContext _db;
    public FaceService(ApplicationDbContext db) { _db = db; }

    public async Task<bool> RegisterDescriptorAsync(Guid userId, string descriptorJson)
    {
        var arr = ParseDescriptor(descriptorJson);
        if (arr == null) return false;

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return false;

        // Deactivate previous descriptors
        var existing = await _db.FaceDescriptors.Where(f => f.UserId == userId && f.IsActive).ToListAsync();
        foreach (var e in existing) e.IsActive = false;

        _db.FaceDescriptors.Add(new FaceDescriptor
        {
            UserId = userId,
            DescriptorData = JsonSerializer.Serialize(arr),
            IsActive = true
        });

        user.FaceDescriptorData = JsonSerializer.Serialize(arr);
        user.IsFaceRegistered = true;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> VerifyDescriptorAsync(Guid userId, string descriptorJson, double threshold = 0.55)
    {
        var input = ParseDescriptor(descriptorJson);
        if (input == null) return false;
        var stored = await _db.FaceDescriptors
            .Where(f => f.UserId == userId && f.IsActive)
            .OrderByDescending(f => f.CreatedAt)
            .FirstOrDefaultAsync();
        if (stored == null) return false;
        var arr = ParseDescriptor(stored.DescriptorData);
        if (arr == null) return false;
        return Distance(input, arr) < threshold;
    }

    public async Task<ApplicationUser?> FindUserByFaceAsync(string descriptorJson, double threshold = 0.55)
    {
        var input = ParseDescriptor(descriptorJson);
        if (input == null) return null;
        var all = await _db.FaceDescriptors
            .Where(f => f.IsActive)
            .Include(f => f.User)
            .ToListAsync();
        ApplicationUser? best = null;
        var bestDist = double.MaxValue;
        foreach (var d in all)
        {
            var stored = ParseDescriptor(d.DescriptorData);
            if (stored == null) continue;
            var dist = Distance(input, stored);
            if (dist < bestDist) { bestDist = dist; best = d.User; }
        }
        return bestDist < threshold ? best : null;
    }

    public double Distance(float[] a, float[] b)
    {
        if (a.Length != b.Length) return double.MaxValue;
        double sum = 0;
        for (int i = 0; i < a.Length; i++)
        {
            var diff = a[i] - b[i];
            sum += diff * diff;
        }
        return Math.Sqrt(sum);
    }

    private static float[]? ParseDescriptor(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try { return JsonSerializer.Deserialize<float[]>(json); }
        catch { return null; }
    }
}
