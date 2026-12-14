using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using RSSFeed.Server.Data;
using MimeKit;
using RSSFeed.Server.Services;
using System.Net;

public class SmtpEmailSender(IOptions<EmailOptions> options) : IEmailSender<ApplicationUser>
{
    private readonly EmailOptions _o = options.Value;

    public async Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink) {
        var query = new Uri(WebUtility.HtmlDecode(confirmationLink)).Query;
        var link = $"{_o.AppBaseUrl.TrimEnd('/')}/confirm-email{query}";

        await SendAsync(email, "Confirm your Et Cetera RSS Feed account",
            $"<p>Click <a href=\"{link}\">here</a> to confirm your email.</p>");
    }

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        SendAsync(email, "Reset your password",
            $"<p>Click <a href=\"{resetLink}\">here</a> to reset your password.</p>");

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode)
    {
        var code = WebUtility.HtmlDecode(resetCode);
        var link = $"{_o.AppBaseUrl.TrimEnd('/')}/reset-password" +
                   $"?email={Uri.EscapeDataString(email)}&code={Uri.EscapeDataString(code)}";
        return SendAsync(email, "Reset your Et Cetera RSS password",
            $"<p>Click <a href=\"{WebUtility.HtmlEncode(link)}\">here</a> to choose a new password.</p>" +
            "<p>If you didn't request this, you can ignore this email.</p>");
    }
    private async Task SendAsync(string to, string subject, string html)
    {
        var msg = new MimeMessage();
        msg.From.Add(new MailboxAddress(_o.FromName, _o.FromAddress));
        msg.To.Add(MailboxAddress.Parse(to));
        msg.Subject = subject;
        msg.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_o.Host, _o.Port,
            _o.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
        if (!string.IsNullOrEmpty(_o.Username))
            await client.AuthenticateAsync(_o.Username, _o.Password ?? string.Empty);
        await client.SendAsync(msg);
        await client.DisconnectAsync(true);
    }
}