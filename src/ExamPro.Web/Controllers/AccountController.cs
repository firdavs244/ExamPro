using System.Security.Claims;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Models.ViewModels;
using ExamPro.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ExamPro.Web.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly IFaceService _face;
    private readonly IEmailService _email;
    private readonly ILogger<AccountController> _log;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
        IFaceService face, IEmailService email, ILogger<AccountController> log)
    { _users = users; _signIn = signIn; _face = face; _email = email; _log = log; }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = await _users.FindByEmailAsync(m.Email);
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError("", "Email yoki parol notoʻgri.");
            return View(m);
        }
        var res = await _signIn.PasswordSignInAsync(user, m.Password, m.RememberMe, lockoutOnFailure: true);
        if (!res.Succeeded)
        {
            ModelState.AddModelError("", "Email yoki parol notoʻgri.");
            return View(m);
        }
        user.LastLoginAt = DateTime.UtcNow;
        await _users.UpdateAsync(user);
        return RedirectAfterLogin(user, m.ReturnUrl);
    }

    [HttpPost, ValidateAntiForgeryToken, EnableRateLimiting("face")]
    public async Task<IActionResult> FaceLogin([FromBody] FaceLoginViewModel m)
    {
        if (m == null || string.IsNullOrWhiteSpace(m.FaceDescriptor))
            return BadRequest(new { error = "Yuz tasviri yoʻq" });
        ApplicationUser? user;
        var email = string.IsNullOrWhiteSpace(m.Email) ? null : m.Email.Trim();
        if (email != null)
        {
            user = await _users.FindByEmailAsync(email);
            if (user == null || !user.IsFaceRegistered)
                return BadRequest(new { error = "Bu hisob uchun yuz qayd qilinmagan" });
            var ok = await _face.VerifyDescriptorAsync(user.Id, m.FaceDescriptor);
            if (!ok) return BadRequest(new { error = "Yuz mos kelmadi" });
        }
        else
        {
            user = await _face.FindUserByFaceAsync(m.FaceDescriptor);
            if (user == null) return BadRequest(new { error = "Mos keluvchi yuz topilmadi" });
        }
        await _signIn.SignInWithClaimsAsync(user, isPersistent: false, new[]
        {
            new Claim("FaceVerified", "true"),
            new Claim("FaceVerifiedAt", DateTime.UtcNow.ToString("O"))
        });
        user.LastLoginAt = DateTime.UtcNow;
        await _users.UpdateAsync(user);
        return Ok(new { redirect = Url.Action("Index", "Dashboard") });
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel m)
    {
        if (!ModelState.IsValid) return View(m);
        if (string.IsNullOrWhiteSpace(m.FaceDescriptor))
        {
            ModelState.AddModelError("FaceDescriptor", "Yuz ID majburiy. Iltimos kameraga qarab yuzingizni qayd qiling.");
            return View(m);
        }
        var user = new ApplicationUser
        {
            UserName = m.Email,
            Email = m.Email,
            FirstName = m.FirstName,
            LastName = m.LastName,
            DateOfBirth = m.DateOfBirth.ToUniversalTime(),
            CreatedAt = DateTime.UtcNow
        };
        var res = await _users.CreateAsync(user, m.Password);
        if (!res.Succeeded)
        {
            foreach (var e in res.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await _users.AddToRoleAsync(user, "Student");

        var faceOk = await _face.RegisterDescriptorAsync(user.Id, m.FaceDescriptor);
        if (!faceOk)
        {
            await _users.DeleteAsync(user);
            ModelState.AddModelError("FaceDescriptor", "Yuz tasvirini saqlab boʻlmadi. Qayta urinib koʻring.");
            return View(m);
        }

        await _email.SendAsync(user.Email!, "ExamPro tizimiga xush kelibsiz",
            $"<h2>Xush kelibsiz {user.FirstName}!</h2><p>ExamPro hisobingiz yaratildi.</p>");

        await _signIn.SignInAsync(user, isPersistent: false);
        return RedirectToAction("Index", "Dashboard");
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize, EnableRateLimiting("face")]
    public async Task<IActionResult> RegisterFace([FromBody] FaceRegisterPayload p)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        if (string.IsNullOrWhiteSpace(p.Descriptor))
            return BadRequest(new { error = "Yuz tasviri yoʻq" });
        var ok = await _face.RegisterDescriptorAsync(uid, p.Descriptor);
        return ok ? Ok(new { ok = true }) : BadRequest(new { error = "Saqlab boʻlmadi" });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize, EnableRateLimiting("face")]
    public async Task<IActionResult> VerifyFaceForExam([FromBody] FaceRegisterPayload p)
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var ok = await _face.VerifyDescriptorAsync(uid, p.Descriptor);
        if (!ok) return BadRequest(new { error = "Yuz mos kelmadi" });

        // Add FaceVerified claim
        var user = await _users.FindByIdAsync(uid.ToString());
        if (user != null)
        {
            await _signIn.RefreshSignInAsync(user);
            await _users.AddClaimAsync(user, new Claim("FaceVerified", "true"));
        }
        return Ok(new { ok = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectAfterLogin(ApplicationUser user, string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        if (User.IsInRole("Admin")) return RedirectToAction("Index", "Admin");
        return RedirectToAction("Index", "Dashboard");
    }

    public class FaceRegisterPayload { public string Descriptor { get; set; } = string.Empty; }
}
