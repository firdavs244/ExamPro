using ExamPro.Web.Models.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ExamPro.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Exam> Exams => Set<Exam>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<ExamSession> ExamSessions => Set<ExamSession>();
    public DbSet<ExamResult> ExamResults => Set<ExamResult>();
    public DbSet<UserAnswer> UserAnswers => Set<UserAnswer>();
    public DbSet<FaceDescriptor> FaceDescriptors => Set<FaceDescriptor>();
    public DbSet<ViolationLog> ViolationLogs => Set<ViolationLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.ProfilePhotoPath).HasMaxLength(500);
        });

        b.Entity<Exam>(e =>
        {
            e.HasOne(x => x.Category).WithMany(c => c.Exams)
                .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.CreatedByUser).WithMany(u => u.CreatedExams)
                .HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.CategoryId);
            e.HasIndex(x => x.IsPublished);
        });

        b.Entity<Question>(e =>
        {
            e.HasOne(x => x.Exam).WithMany(ex => ex.Questions)
                .HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.ExamId);
        });

        b.Entity<Answer>(e =>
        {
            e.HasOne(x => x.Question).WithMany(q => q.Answers)
                .HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ExamSession>(e =>
        {
            e.HasOne(x => x.Exam).WithMany(ex => ex.Sessions)
                .HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.User).WithMany(u => u.ExamSessions)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.UserId, x.ExamId });
            e.HasIndex(x => x.Status);
        });

        b.Entity<UserAnswer>(e =>
        {
            e.HasOne(x => x.ExamSession).WithMany(s => s.UserAnswers)
                .HasForeignKey(x => x.ExamSessionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Question).WithMany()
                .HasForeignKey(x => x.QuestionId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ExamSessionId, x.QuestionId }).IsUnique();
        });

        b.Entity<ExamResult>(e =>
        {
            e.Property(x => x.Score).HasColumnType("numeric(8,2)");
            e.Property(x => x.Percentage).HasColumnType("numeric(5,2)");
            e.HasOne(x => x.ExamSession).WithOne(s => s.Result!)
                .HasForeignKey<ExamResult>(x => x.ExamSessionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany(u => u.ExamResults)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Exam).WithMany()
                .HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.UserId);
            e.HasIndex(x => x.ExamId);
            e.HasIndex(x => x.CompletedAt);
        });

        b.Entity<FaceDescriptor>(e =>
        {
            e.HasOne(x => x.User).WithMany(u => u.FaceDescriptors)
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(x => x.UserId);
        });

        b.Entity<ViolationLog>(e =>
        {
            e.HasOne(x => x.ExamSession).WithMany(s => s.Violations)
                .HasForeignKey(x => x.ExamSessionId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany()
                .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.OccurredAt);
            e.HasIndex(x => x.ExamSessionId);
        });
    }
}
