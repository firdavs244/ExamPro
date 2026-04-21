using ExamPro.Web.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ExamPro.Web.Models.Domain;

namespace ExamPro.Web.Controllers;

[Authorize]
public class ResultController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public ResultController(ApplicationDbContext db, UserManager<ApplicationUser> users) { _db = db; _users = users; }

    public async Task<IActionResult> Index()
    {
        var uid = Guid.Parse(_users.GetUserId(User)!);
        var list = await _db.ExamResults.AsNoTracking()
            .Include(r => r.Exam)
            .Where(r => r.UserId == uid)
            .OrderByDescending(r => r.CompletedAt)
            .ToListAsync();
        return View(list);
    }
}
