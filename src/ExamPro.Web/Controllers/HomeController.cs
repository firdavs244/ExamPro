using Microsoft.AspNetCore.Mvc;

namespace ExamPro.Web.Controllers;

public class HomeController : Controller
{
    public IActionResult Index() => View();
    public IActionResult Privacy() => View();

    [Route("Home/Error/{code:int?}")]
    public IActionResult Error(int? code) { ViewData["Code"] = code ?? 500; return View(); }
}
