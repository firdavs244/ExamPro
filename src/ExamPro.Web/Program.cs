using System.Text;
using System.Threading.RateLimiting;
using ExamPro.Web.Data;
using ExamPro.Web.Hubs;
using ExamPro.Web.Middleware;
using ExamPro.Web.Models.Domain;
using ExamPro.Web.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Prometheus;
using Prometheus.DotNetRuntime;
using Serilog;
using StackExchange.Redis;

// ---- .NET Runtime metrics (GC, threadpool, contention, exceptions, JIT) ----
IDisposable? dotnetRuntimeStats = DotNetRuntimeStatsBuilder
    .Customize()
    .WithContentionStats()
    .WithJitStats()
    .WithThreadPoolStats()
    .WithGcStats()
    .WithExceptionStats()
    .StartCollecting();

var builder = WebApplication.CreateBuilder(args);

// ---- Serilog ----
builder.Host.UseSerilog((ctx, lc) => lc.ReadFrom.Configuration(ctx.Configuration));

// ---- Settings binding ----
builder.Services.Configure<ExamSettings>(builder.Configuration.GetSection("ExamSettings"));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

// ---- Database ----
var conn = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ApplicationDbContext>(o => o.UseNpgsql(conn));

// ---- Identity ----
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(o =>
    {
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = false;
        o.Password.RequiredLength = 8;
        o.User.RequireUniqueEmail = true;
        o.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
});

// ---- Redis ----
var redisConn = builder.Configuration.GetConnectionString("Redis")!;
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
{
    var opts = ConfigurationOptions.Parse(redisConn);
    opts.AbortOnConnectFail = false;
    opts.ConnectRetry = 5;
    return ConnectionMultiplexer.Connect(opts);
});
builder.Services.AddStackExchangeRedisCache(o => o.Configuration = redisConn);

// ---- App services ----
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IFaceService, FaceService>();
builder.Services.AddScoped<ICacheService, CacheService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IViolationService, ViolationService>();

// ---- SignalR ----
builder.Services.AddSignalR();

// ---- JWT (for SignalR/API auth) ----
var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "change-me-please-make-it-long-32+chars";
var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret));
builder.Services.AddAuthentication()
    .AddJwtBearer("ExamProJwt", o =>
    {
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = key
        };
    });

// ---- Authorization policies ----
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("RequireAdmin", p => p.RequireRole("Admin"));
    o.AddPolicy("RequireTeacher", p => p.RequireRole("Teacher", "Admin"));
    o.AddPolicy("RequireStudent", p => p.RequireRole("Student", "Teacher", "Admin"));
    o.AddPolicy("RequireFaceVerified", p =>
        p.RequireAuthenticatedUser().RequireClaim("FaceVerified", "true"));
});

// ---- Rate limiting ----
builder.Services.AddRateLimiter(o =>
{
    o.AddFixedWindowLimiter("login", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromMinutes(15);
        opt.QueueLimit = 0;
    });
    o.AddFixedWindowLimiter("face", opt =>
    {
        opt.PermitLimit = 10;
        opt.Window = TimeSpan.FromHours(1);
        opt.QueueLimit = 0;
    });
    o.RejectionStatusCode = 429;
});

// ---- Health checks (Prometheus exporter included) ----
builder.Services.AddHealthChecks()
    .AddNpgSql(conn!, name: "postgres", tags: new[] { "ready" })
    .AddRedis(redisConn, name: "redis", tags: new[] { "ready" })
    .ForwardToPrometheus();

// ---- MVC ----
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ---- Middleware pipeline ----
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Error/{0}");
app.UseStaticFiles(new StaticFileOptions { ServeUnknownFileTypes = true, DefaultContentType = "application/octet-stream" });
app.UseRouting();

// ---- Prometheus HTTP request metrics (must be after UseRouting) ----
app.UseHttpMetrics(options =>
{
    options.AddCustomLabel("host", ctx => ctx.Request.Host.Host);
});

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AntiCheatMiddleware>();
app.UseMiddleware<ExamSecurityMiddleware>();

app.MapHealthChecks("/health");
// ---- Prometheus scrape endpoint ----
app.MapMetrics("/metrics");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
app.MapHub<ExamHub>("/hubs/exam");

// ---- DB init + Seed ----
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var logger = sp.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = sp.GetRequiredService<ApplicationDbContext>();
        for (int i = 0; i < 10; i++)
        {
            try { await db.Database.EnsureCreatedAsync(); break; }
            catch (Exception ex) when (i < 9)
            {
                logger.LogWarning(ex, "DB not ready, retrying in 3s ({Attempt}/10)", i + 1);
                await Task.Delay(3000);
            }
        }
        await SeedData.InitializeAsync(sp);
        logger.LogInformation("Startup complete: DB ready, seed applied.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Startup error during DB init/seed.");
    }
}

try
{
    app.Run();
}
finally
{
    dotnetRuntimeStats?.Dispose();
}
