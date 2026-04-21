using Microsoft.AspNetCore.Identity;

namespace ExamPro.Web.Models.Domain;

public class ApplicationUser : IdentityUser<Guid>
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string? ProfilePhotoPath { get; set; }
    public string? FaceDescriptorData { get; set; }
    public bool IsFaceRegistered { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastLoginAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public ICollection<FaceDescriptor> FaceDescriptors { get; set; } = new List<FaceDescriptor>();
    public ICollection<ExamSession> ExamSessions { get; set; } = new List<ExamSession>();
    public ICollection<ExamResult> ExamResults { get; set; } = new List<ExamResult>();
    public ICollection<Exam> CreatedExams { get; set; } = new List<Exam>();
}
