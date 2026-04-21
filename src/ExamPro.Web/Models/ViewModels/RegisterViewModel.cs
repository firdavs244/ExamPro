using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.ViewModels;

public class RegisterViewModel
{
    [Required, MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required, MaxLength(100)] public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Date)] public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-18);

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [DataType(DataType.Password), Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;

    /// <summary>JSON-encoded 128-float face descriptor captured client-side. Required — face ID is mandatory.</summary>
    [Required(ErrorMessage = "Yuz ID majburiy. Iltimos kameraga qarab yuzingizni qayd qiling.")]
    public string? FaceDescriptor { get; set; }
}
