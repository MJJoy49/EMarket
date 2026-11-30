using EMarket.BLL.Common;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EMarket.BLL.Email
{
    // Sends mail with SMTP
    public class SmtpEmailSender : IEmailSender
    {
        private readonly EmailSettings _settings;

        public SmtpEmailSender(IOptions<EmailSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct = default)
        {
            // Build the message
            MimeMessage message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;

            BodyBuilder builder = new BodyBuilder();
            builder.HtmlBody = htmlBody;
            message.Body = builder.ToMessageBody();

            // Connect, sign in, send
            using (SmtpClient client = new SmtpClient())
            {
                SecureSocketOptions security = SecureSocketOptions.None;
                if (_settings.UseStartTls)
                {
                    security = SecureSocketOptions.StartTls;
                }

                await client.ConnectAsync(_settings.Host, _settings.Port, security, ct);

                if (!string.IsNullOrEmpty(_settings.UserName))
                {
                    await client.AuthenticateAsync(_settings.UserName, _settings.Password, ct);
                }

                await client.SendAsync(message, ct);
                await client.DisconnectAsync(true, ct);
            }
        }
    }
}
