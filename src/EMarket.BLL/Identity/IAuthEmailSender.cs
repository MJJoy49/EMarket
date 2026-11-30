namespace EMarket.BLL.Identity
{
    // Sends the auth emails
    public interface IAuthEmailSender
    {
        Task SendVerifyEmailAsync(string toEmail, string rawToken, CancellationToken ct = default);

        Task SendResetPasswordAsync(string toEmail, string rawToken, CancellationToken ct = default);
    }
}
