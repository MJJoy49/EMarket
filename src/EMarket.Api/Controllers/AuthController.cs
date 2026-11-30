using System.Security.Claims;
using EMarket.BLL.Common;
using EMarket.BLL.Identity;
using EMarket.Shared.Constants;
using EMarket.Shared.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EMarket.Api.Controllers
{
    [ApiController]
    [Route("api/v1/auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _auth;

        public AuthController(IAuthService auth)
        {
            _auth = auth;
        }

        // Create a buyer account (guests only)
        [AllowAnonymous]
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
        {
            // Signed-in users cannot register again
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                throw new AppException(Messages.NotAllowed, 403);
            }

            RegisterResponse response = await _auth.RegisterAsync(request, ct);
            return StatusCode(StatusCodes.Status201Created, response);
        }

        // Check email and password, return access and refresh token
        [AllowAnonymous]
        [EnableRateLimiting("login")]
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        {
            LoginResponse response = await _auth.LoginAsync(request, GetIp(), ct);
            return Ok(response);
        }

        // Swap an old refresh token for a new pair
        [AllowAnonymous]
        [HttpPost("refresh")]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest request, CancellationToken ct)
        {
            LoginResponse response = await _auth.RefreshAsync(request, GetIp(), ct);
            return Ok(response);
        }

        // End the session
        [AllowAnonymous]
        [HttpPost("logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutRequest request, CancellationToken ct)
        {
            await _auth.LogoutAsync(request, ct);
            return NoContent();
        }

        // Confirm the email from the 24-hour link
        [AllowAnonymous]
        [HttpPost("verify-email")]
        public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailRequest request, CancellationToken ct)
        {
            await _auth.VerifyEmailAsync(request, ct);
            return NoContent();
        }

        // Send a new verification link (max 3 per hour)
        [Authorize]
        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerification(CancellationToken ct)
        {
            await _auth.ResendVerificationAsync(CurrentUserId(), ct);
            return NoContent();
        }

        // Send a reset link (same answer for any email)
        [AllowAnonymous]
        [EnableRateLimiting("login")]
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
        {
            await _auth.ForgotPasswordAsync(request, ct);
            return Ok(new { message = Messages.ResetLinkSent });
        }

        // Set a new password with the 30-minute link
        [AllowAnonymous]
        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
        {
            await _auth.ResetPasswordAsync(request, ct);
            return NoContent();
        }

        // Change password while signed in
        [Authorize]
        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken ct)
        {
            await _auth.ChangePasswordAsync(CurrentUserId(), request, ct);
            return NoContent();
        }

        // Client IP address
        private string? GetIp()
        {
            if (HttpContext.Connection.RemoteIpAddress == null)
            {
                return null;
            }
            return HttpContext.Connection.RemoteIpAddress.ToString();
        }

        // User id from the token ("sub" claim)
        private Guid CurrentUserId()
        {
            string? sub = User.FindFirstValue("sub");
            Guid id;
            if (!Guid.TryParse(sub, out id))
            {
                throw new AppException(Messages.NotAllowed, 401);
            }
            return id;
        }
    }
}
