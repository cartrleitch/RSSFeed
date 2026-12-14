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
        var uri = new UriBuilder(WebUtility.HtmlDecode(confirmationLink)) { Path = "/confirm-email" };
        var link = WebUtility.HtmlEncode(uri.ToString());

        await SendAsync(email, "Confirm your Et Cetera RSS Feed account",
            $"<p>Click <a href=\"{link}\">here</a> to confirm your email.</p>");
    }

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink) =>
        SendAsync(email, "Reset your password",
            $"<p>Click <a href=\"{resetLink}\">here</a> to reset your password.</p>");

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode) =>
        SendAsync(email, "Your password reset code", $"<p>Your code: <b>{resetCode}</b></p>");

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