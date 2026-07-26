using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace AlRiwaf.Api.Services;

public interface IEmailSender
{
    Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default);
    bool IsConfigured { get; }
}

public class SmtpEmailSender(IConfiguration config, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public bool IsConfigured
    {
        get
        {
            var host = config["Email:SmtpHost"];
            return !string.IsNullOrWhiteSpace(host);
        }
    }

    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
    {
        var host = config["Email:SmtpHost"];
        var from = config["Email:FromAddress"] ?? "noreply@alriwaf.local";
        var fromName = config["Email:FromName"] ?? "AL-RIWAF";

        if (string.IsNullOrWhiteSpace(host))
        {
            logger.LogWarning(
                "[DEV EMAIL] SMTP belum dikonfigurasi. Ke: {To} | Subjek: {Subject}\n{Body}",
                toEmail, subject, htmlBody);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, from));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = htmlBody };

        var port = int.TryParse(config["Email:SmtpPort"], out var p) ? p : 587;
        var user = config["Email:SmtpUser"] ?? string.Empty;
        var pass = config["Email:SmtpPass"] ?? string.Empty;
        var useSsl = !string.Equals(config["Email:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, useSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto, ct);
        if (!string.IsNullOrWhiteSpace(user))
            await client.AuthenticateAsync(user, pass, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}
