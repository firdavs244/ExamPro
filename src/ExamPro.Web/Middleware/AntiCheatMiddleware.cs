namespace ExamPro.Web.Middleware;

/// <summary>Adds anti-cache + anti-frame headers for /Exam/Take routes.</summary>
public class AntiCheatMiddleware
{
    private readonly RequestDelegate _next;
    public AntiCheatMiddleware(RequestDelegate next) { _next = next; }

    public Task Invoke(HttpContext ctx)
    {
        var p = ctx.Request.Path.Value ?? "";
        if (p.StartsWith("/Exam/Take", StringComparison.OrdinalIgnoreCase))
        {
            ctx.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
            ctx.Response.Headers["Pragma"] = "no-cache";
            ctx.Response.Headers["X-Frame-Options"] = "DENY";
            ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Response.Headers["Referrer-Policy"] = "no-referrer";
        }
        return _next(ctx);
    }
}
