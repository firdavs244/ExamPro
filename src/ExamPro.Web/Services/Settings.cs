namespace ExamPro.Web.Services;

public class ExamSettings
{
    public int DefaultDurationMinutes { get; set; } = 30;
    public int MaxViolationsAllowed { get; set; } = 5;
    public int FaceCheckIntervalSeconds { get; set; } = 8;
    public double FaceDistanceThreshold { get; set; } = 0.55;
    public int FaceMaxConsecutiveFailures { get; set; } = 5;
    public int TimerSyncIntervalSeconds { get; set; } = 30;
}

public class EmailSettings
{
    public string SmtpServer { get; set; } = "localhost";
    public int SmtpPort { get; set; } = 1025;
    public string FromEmail { get; set; } = "noreply@exampro.uz";
    public string FromName { get; set; } = "ExamPro";
    public bool UseSsl { get; set; }
    public string Username { get; set; } = "";
    public string Password { get; set; } = "";
}

public class JwtSettings
{
    public string Issuer { get; set; } = "ExamPro";
    public string Audience { get; set; } = "ExamPro.Users";
    public string Secret { get; set; } = "";
    public int ExpiresMinutes { get; set; } = 120;
}
