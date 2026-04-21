using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ExamPro.Web.Services;

public interface IEmailService
{
    Task SendAsync(string to, string subject, string htmlBody);
}

public class EmailService : IEmailService
{
    private readonly EmailSettings _s;
    private readonly ILogger<EmailService> _log;
    public EmailService(IOptions<EmailSettings> s, ILogger<EmailService> log) { _s = s.Value; _log = log; }

    public async Task SendAsync(string to, string subject, string htmlBody)
    {
        try
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_s.FromName, _s.FromEmail));
            msg.To.Add(MailboxAddress.Parse(to));
            msg.Subject = subject;
            msg.Body = new TextPart(MimeKit.Text.TextFormat.Html) { Text = htmlBody };

            using var client = new SmtpClient();
            await client.ConnectAsync(_s.SmtpServer, _s.SmtpPort,
                _s.UseSsl ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.None);
            if (!string.IsNullOrEmpty(_s.Username))
                await client.AuthenticateAsync(_s.Username, _s.Password);
            await client.SendAsync(msg);
            await client.DisconnectAsync(true);
            _log.LogInformation("Email sent to {To} subject {Subject}", to, subject);
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "Email send failed to {To}", to);
        }
    }
}
