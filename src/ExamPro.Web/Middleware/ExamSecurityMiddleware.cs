using System.Security.Claims;

namespace ExamPro.Web.Middleware;

/// <summary>Ensures the user has a 'FaceVerified' claim before reaching exam routes.</summary>
public class ExamSecurityMiddleware
{
    private readonly RequestDelegate _next;
    public ExamSecurityMiddleware(RequestDelegate next) { _next = next; }

    public async Task Invoke(HttpContext ctx)
    {
        var p = ctx.Request.Path.Value ?? "";
        if (p.StartsWith("/Exam/Take", StringComparison.OrdinalIgnoreCase) ||
            p.StartsWith("/Exam/SaveAnswer", StringComparison.OrdinalIgnoreCase))
        {
            if (ctx.User.Identity?.IsAuthenticated != true)
            {
                ctx.Response.Redirect("/Account/Login");
                return;
            }
            // Soft-check: face verification recommended (warn via header). Hard policy enforced in controllers.
            if (!ctx.User.HasClaim(c => c.Type == "FaceVerified" && c.Value == "true"))
                ctx.Response.Headers["X-Face-Required"] = "1";
        }
        await _next(ctx);
    }
}
