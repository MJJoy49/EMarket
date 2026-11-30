using EMarket.BLL.Common;
using EMarket.BLL.Email;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EMarket.BLL.Identity
{
    // Builds the auth emails and sends them
    public class AuthEmailSender : IAuthEmailSender
    {
        private readonly IEmailSender _email;
        private readonly AppSettings _app;
        private readonly ILogger<AuthEmailSender> _logger;

        public AuthEmailSender(IEmailSender email, IOptions<AppSettings> app, ILogger<AuthEmailSender> logger)
        {
            _email = email;
            _app = app.Value;
            _logger = logger;
        }

        public Task SendVerifyEmailAsync(string toEmail, string rawToken, CancellationToken ct = default)
        {
            string link = $"{_app.WebBaseUrl}/verify-email?token={rawToken}";
            string body = "<p>Welcome to EMarket!</p>" +
                          "<p>Confirm your email (link works for 24 hours):</p>" +
                          $"<p><a href=\"{link}\">Verify my email</a></p>";

            return SafeSendAsync(toEmail, "Verify your EMarket email", body, ct);
        }

        public Task SendResetPasswordAsync(string toEmail, string rawToken, CancellationToken ct = default)
        {
            string link = $"{_app.WebBaseUrl}/reset-password?token={rawToken}";
            string body = "<p>We got a request to reset your password.</p>" +
                          "<p>This link works for 30 minutes:</p>" +
                          $"<p><a href=\"{link}\">Reset my password</a></p>" +
                          "<p>If this was not you, ignore this email.</p>";

            return SafeSendAsync(toEmail, "Reset your EMarket password", body, ct);
        }

        // A mail error must not break register or forgot password
        private async Task SafeSendAsync(string toEmail, string subject, string body, CancellationToken ct)
        {
            try
            {
                await _email.SendAsync(toEmail, subject, body, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not send email to {Email}", toEmail);
            }
        }
    }
}
