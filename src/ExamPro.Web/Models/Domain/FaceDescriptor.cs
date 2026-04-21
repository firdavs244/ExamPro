namespace ExamPro.Web.Models.Domain;

public class FaceDescriptor
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public ApplicationUser? User { get; set; }

    /// <summary>JSON-serialized 128-float array.</summary>
    public string DescriptorData { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}
