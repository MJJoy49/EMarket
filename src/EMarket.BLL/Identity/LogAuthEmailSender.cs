using Microsoft.Extensions.Logging;

namespace EMarket.BLL.Identity
{
    // Not used now: writes the token to the log instead of sending an email
    public class LogAuthEmailSender : IAuthEmailSender
    {
        private readonly ILogger<LogAuthEmailSender> _logger;

        public LogAuthEmailSender(ILogger<LogAuthEmailSender> logger)
        {
            _logger = logger;
        }

        public Task SendVerifyEmailAsync(string toEmail, string rawToken, CancellationToken ct = default)
        {
            _logger.LogWarning("VERIFY EMAIL for {Email} -> token: {Token}", toEmail, rawToken);
            return Task.CompletedTask;
        }

        public Task SendResetPasswordAsync(string toEmail, string rawToken, CancellationToken ct = default)
        {
            _logger.LogWarning("RESET PASSWORD for {Email} -> token: {Token}", toEmail, rawToken);
            return Task.CompletedTask;
        }
    }
}
