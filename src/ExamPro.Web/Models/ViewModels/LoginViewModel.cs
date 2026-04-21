using System.ComponentModel.DataAnnotations;

namespace ExamPro.Web.Models.ViewModels;

public class LoginViewModel
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required, DataType(DataType.Password)] public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}

public class FaceLoginViewModel
{
    [EmailAddress] public string? Email { get; set; }
    [Required] public string FaceDescriptor { get; set; } = string.Empty;
    public string? ReturnUrl { get; set; }
}
