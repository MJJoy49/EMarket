using EMarket.Shared.Dtos;

namespace EMarket.BLL.Identity
{
    public interface IAuthService
    {
        Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);

        Task<LoginResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default);

        Task<LoginResponse> RefreshAsync(RefreshRequest request, string? ipAddress, CancellationToken ct = default);

        Task LogoutAsync(LogoutRequest request, CancellationToken ct = default);

        Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default);

        Task ResendVerificationAsync(Guid userId, CancellationToken ct = default);

        Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default);

        Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);

        Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default);
    }
}
