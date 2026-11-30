using System.Security.Cryptography;
using System.Text;
using EMarket.BLL.Common;
using EMarket.DAL.Data;
using EMarket.Domain.Entities;
using EMarket.Shared.Constants;
using EMarket.Shared.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EMarket.BLL.Identity
{
    public class AuthService : IAuthService
    {
        // Verify email settings
        private const string VerifyEmailPurpose = "VerifyEmail";
        private const int VerifyEmailHours = 24;
        private const int MaxResendPerHour = 3;

        // Reset password settings
        private const string ResetPasswordPurpose = "ResetPassword";
        private const int ResetPasswordMinutes = 30;
        private const int MaxResetPerHour = 3;

        // Login lock settings
        private const int MaxFailedAttempts = 5;
        private const int LockoutMinutes = 15;

        private readonly AppDbContext _db;
        private readonly IPasswordHasher<User> _hasher;
        private readonly IAccessTokenIssuer _tokens;
        private readonly IAuthEmailSender _email;
        private readonly JwtSettings _jwt;

        public AuthService(
            AppDbContext db,
            IPasswordHasher<User> hasher,
            IAccessTokenIssuer tokens,
            IAuthEmailSender email,
            IOptions<JwtSettings> jwt)
        {
            _db = db;
            _hasher = hasher;
            _tokens = tokens;
            _email = email;
            _jwt = jwt.Value;
        }

        // Register a new buyer
        public async Task<RegisterResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
        {
            // Clean the input
            string email = request.Email.Trim().ToLowerInvariant();
            string phone = request.Phone.Trim();

            // Block very common passwords
            if (PasswordPolicy.IsCommon(request.Password))
            {
                throw new AppException(Messages.PasswordCommon, 400);
            }

            // Email must be unique
            bool emailTaken = await _db.Users.AnyAsync(u => u.Email == email, ct);
            if (emailTaken)
            {
                throw new AppException(Messages.EmailTaken, 409);
            }

            // Load the Buyer role
            AspNetRole? buyerRole = await _db.AspNetRoles
                .FirstOrDefaultAsync(r => r.NormalizedName == Roles.Buyer.ToUpperInvariant(), ct);
            if (buyerRole == null)
            {
                throw new AppException("Buyer role is missing in the database.", 500);
            }

            // Create the user
            User user = new User();
            user.FullName = request.FullName.Trim();
            user.Email = email;
            user.Phone = phone;
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.Status = "Active";
            user.EmailConfirmed = false;
            user.MustChangePassword = false;

            // Save the hash, never the password
            user.PasswordHash = _hasher.HashPassword(user, request.Password);

            // Role is always Buyer
            user.Roles.Add(buyerRole);

            // Email verification token
            string rawToken;
            EmailToken verifyToken = NewVerifyEmailToken(out rawToken);
            user.EmailTokens.Add(verifyToken);

            // Welcome notification
            Notification welcome = new Notification();
            welcome.User = user;
            welcome.Type = "Welcome";
            welcome.Title = "Welcome to EMarket";
            welcome.Message = "Your account is ready. Verify your email to place orders.";
            _db.Notifications.Add(welcome);

            // Save everything together
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            // Send the verification link
            await _email.SendVerifyEmailAsync(user.Email, rawToken, ct);

            return new RegisterResponse();
        }

        // Check email and password, return tokens
        public async Task<LoginResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken ct = default)
        {
            string email = request.Email.Trim().ToLowerInvariant();
            DateTime now = DateTime.UtcNow;

            // Find the user (same error for unknown email and wrong password)
            User? user = await _db.Users
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted, ct);
            if (user == null)
            {
                throw new AppException(Messages.InvalidCredentials, 401);
            }

            // Is the account locked?
            if (user.LockoutEnd != null && user.LockoutEnd > now)
            {
                throw new AppException(LockedMessage(), 423);
            }

            // Check the password
            PasswordVerificationResult check = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
            if (check == PasswordVerificationResult.Failed)
            {
                user.FailedLoginCount++;
                if (user.FailedLoginCount >= MaxFailedAttempts)
                {
                    user.LockoutEnd = now.AddMinutes(LockoutMinutes);
                    user.FailedLoginCount = 0;
                }
                user.UpdatedAt = now;
                await _db.SaveChangesAsync(ct);

                throw new AppException(Messages.InvalidCredentials, 401);
            }

            // Blocked or deleted accounts cannot sign in
            if (user.Status != "Active")
            {
                throw new AppException(Messages.AccountBlocked, 403);
            }

            // Success: reset the counters
            user.FailedLoginCount = 0;
            user.LockoutEnd = null;
            if (check == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, request.Password);
            }
            user.UpdatedAt = now;

            // New session = new token family (1 day, or 30 days with Remember me)
            int days = _jwt.RefreshTokenDays;
            if (request.RememberMe)
            {
                days = _jwt.RememberMeDays;
            }
            TimeSpan lifetime = TimeSpan.FromDays(days);

            string rawRefresh;
            RefreshToken refresh = NewRefreshToken(user.Id, Guid.NewGuid(), ipAddress, now, lifetime, out rawRefresh);
            _db.RefreshTokens.Add(refresh);
            await _db.SaveChangesAsync(ct);

            return BuildTokenResponse(user, rawRefresh, now);
        }

        // Swap an old refresh token for a new pair
        public async Task<LoginResponse> RefreshAsync(RefreshRequest request, string? ipAddress, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;
            string hash = HashToken(request.RefreshToken.Trim());

            RefreshToken? token = await _db.RefreshTokens
                .Include(t => t.User).ThenInclude(u => u.Roles)
                .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
            if (token == null)
            {
                throw new AppException(Messages.InvalidRefreshToken, 401);
            }

            // Used token again = maybe stolen: revoke all tokens of this user
            if (token.UsedAt != null)
            {
                await _db.RefreshTokens
                    .Where(t => t.UserId == token.UserId && t.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(t => t.RevokedAt, now)
                        .SetProperty(t => t.UpdatedAt, now), ct);

                throw new AppException(Messages.InvalidRefreshToken, 401);
            }

            // Logged out or expired
            if (token.RevokedAt != null || token.ExpiresAt <= now)
            {
                throw new AppException(Messages.InvalidRefreshToken, 401);
            }

            User user = token.User;
            if (user.IsDeleted || user.Status != "Active")
            {
                throw new AppException(Messages.AccountBlocked, 403);
            }

            // Swap: the new token keeps the same lifetime (1 or 30 days)
            TimeSpan lifetime = token.ExpiresAt - token.CreatedAt;
            string rawNext;
            RefreshToken next = NewRefreshToken(user.Id, token.FamilyId, ipAddress, now, lifetime, out rawNext);
            token.UsedAt = now;
            token.UpdatedAt = now;
            token.ReplacedByToken = next;
            _db.RefreshTokens.Add(next);
            await _db.SaveChangesAsync(ct);

            return BuildTokenResponse(user, rawNext, now);
        }

        // End the session
        public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;
            string hash = HashToken(request.RefreshToken.Trim());

            Guid? familyId = await _db.RefreshTokens
                .Where(t => t.TokenHash == hash)
                .Select(t => (Guid?)t.FamilyId)
                .FirstOrDefaultAsync(ct);

            // Unknown token: nothing to end
            if (familyId == null)
            {
                return;
            }

            // End the whole session (every token of this family)
            await _db.RefreshTokens
                .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.UpdatedAt, now), ct);
        }

        // Confirm the email from the link
        public async Task VerifyEmailAsync(VerifyEmailRequest request, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;
            string hash = HashToken(request.Token.Trim());

            EmailToken? token = await _db.EmailTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == VerifyEmailPurpose, ct);

            // Unknown, used or expired: same message
            if (token == null || token.UsedAt != null || token.ExpiresAt <= now)
            {
                throw new AppException(Messages.InvalidLink, 400);
            }

            // Use the link once and mark the email verified
            token.UsedAt = now;
            token.UpdatedAt = now;
            token.User.EmailConfirmed = true;
            token.User.UpdatedAt = now;

            await _db.SaveChangesAsync(ct);
        }

        // Send a new verification link
        public async Task ResendVerificationAsync(Guid userId, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;

            User? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, ct);
            if (user == null)
            {
                throw new AppException(Messages.NotAllowed, 401);
            }

            // Already verified: nothing to do
            if (user.EmailConfirmed)
            {
                return;
            }

            // The first token (made at registration) is not a resend
            Guid firstTokenId = await _db.EmailTokens
                .Where(t => t.UserId == userId && t.Purpose == VerifyEmailPurpose)
                .OrderBy(t => t.CreatedAt)
                .Select(t => t.Id)
                .FirstOrDefaultAsync(ct);

            // Max 3 resends in one hour
            DateTime since = now.AddHours(-1);
            List<DateTime> recent = await _db.EmailTokens
                .Where(t => t.UserId == userId
                            && t.Purpose == VerifyEmailPurpose
                            && t.CreatedAt >= since
                            && t.Id != firstTokenId)
                .Select(t => t.CreatedAt)
                .ToListAsync(ct);

            if (recent.Count >= MaxResendPerHour)
            {
                int wait = (int)Math.Ceiling((recent.Min().AddHours(1) - now).TotalSeconds);
                AppException tooMany = new AppException(Messages.TooManyLinks, 429);
                tooMany.RetryAfterSeconds = Math.Max(wait, 1);
                throw tooMany;
            }

            // New token, then send
            string rawToken;
            EmailToken verifyToken = NewVerifyEmailToken(out rawToken);
            verifyToken.UserId = user.Id;
            _db.EmailTokens.Add(verifyToken);
            await _db.SaveChangesAsync(ct);

            await _email.SendVerifyEmailAsync(user.Email, rawToken, ct);
        }

        // Send a reset link (answer is the same for any email)
        public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;
            string email = request.Email.Trim().ToLowerInvariant();

            User? user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email && !u.IsDeleted, ct);

            // Unknown or inactive: do nothing
            if (user == null || user.Status != "Active")
            {
                return;
            }

            // Max 3 links per hour: extra requests are ignored
            DateTime since = now.AddHours(-1);
            int recent = await _db.EmailTokens.CountAsync(t =>
                t.UserId == user.Id && t.Purpose == ResetPasswordPurpose && t.CreatedAt >= since, ct);
            if (recent >= MaxResetPerHour)
            {
                return;
            }

            // Older unused links stop working
            await _db.EmailTokens
                .Where(t => t.UserId == user.Id && t.Purpose == ResetPasswordPurpose
                            && t.UsedAt == null && t.ExpiresAt > now)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.ExpiresAt, now), ct);

            // New link (raw goes to the user, hash to the database)
            string raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            EmailToken resetToken = new EmailToken();
            resetToken.UserId = user.Id;
            resetToken.Purpose = ResetPasswordPurpose;
            resetToken.TokenHash = HashToken(raw);
            resetToken.ExpiresAt = now.AddMinutes(ResetPasswordMinutes);
            _db.EmailTokens.Add(resetToken);
            await _db.SaveChangesAsync(ct);

            await _email.SendResetPasswordAsync(user.Email, raw, ct);
        }

        // Set a new password with the link
        public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;
            string hash = HashToken(request.Token.Trim());

            EmailToken? token = await _db.EmailTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == ResetPasswordPurpose, ct);

            // Unknown, used or expired: same message
            if (token == null || token.UsedAt != null || token.ExpiresAt <= now || token.User.IsDeleted)
            {
                throw new AppException(Messages.InvalidLink, 400);
            }

            // Block very common passwords
            if (PasswordPolicy.IsCommon(request.NewPassword))
            {
                throw new AppException(Messages.PasswordCommon, 400);
            }

            // Use the link once and set the new password
            User user = token.User;
            token.UsedAt = now;
            token.UpdatedAt = now;

            user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
            user.SecurityStamp = Guid.NewGuid().ToString("N");   // old access tokens go stale
            user.FailedLoginCount = 0;
            user.LockoutEnd = null;
            user.MustChangePassword = false;
            user.UpdatedAt = now;
            await _db.SaveChangesAsync(ct);

            // Sign out everywhere
            await _db.RefreshTokens
                .Where(t => t.UserId == user.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.UpdatedAt, now), ct);
        }

        // Change password while signed in
        public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken ct = default)
        {
            DateTime now = DateTime.UtcNow;

            User? user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId && !u.IsDeleted, ct);
            if (user == null || user.Status != "Active")
            {
                throw new AppException(Messages.NotAllowed, 401);
            }

            // Old password must match
            PasswordVerificationResult check = _hasher.VerifyHashedPassword(user, user.PasswordHash, request.OldPassword);
            if (check == PasswordVerificationResult.Failed)
            {
                throw new AppException(Messages.WrongOldPassword, 400);
            }

            // Block very common passwords
            if (PasswordPolicy.IsCommon(request.NewPassword))
            {
                throw new AppException(Messages.PasswordCommon, 400);
            }

            // Save the new password
            user.PasswordHash = _hasher.HashPassword(user, request.NewPassword);
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.MustChangePassword = false;
            user.UpdatedAt = now;
            await _db.SaveChangesAsync(ct);

            // Current session (family) stays, all others are signed out
            Guid? keepFamily = null;
            if (!string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                string hash = HashToken(request.RefreshToken.Trim());
                keepFamily = await _db.RefreshTokens
                    .Where(t => t.TokenHash == hash && t.UserId == userId)
                    .Select(t => (Guid?)t.FamilyId)
                    .FirstOrDefaultAsync(ct);
            }

            await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null
                            && (keepFamily == null || t.FamilyId != keepFamily))
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.RevokedAt, now)
                    .SetProperty(t => t.UpdatedAt, now), ct);
        }

        // Email token: raw goes to the user, hash to the database
        private static EmailToken NewVerifyEmailToken(out string raw)
        {
            raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

            EmailToken entity = new EmailToken();
            entity.Purpose = VerifyEmailPurpose;
            entity.TokenHash = HashToken(raw);
            entity.ExpiresAt = DateTime.UtcNow.AddHours(VerifyEmailHours);
            return entity;
        }

        // Refresh token row: raw goes to the client, hash to the database
        private static RefreshToken NewRefreshToken(
            Guid userId, Guid familyId, string? ip, DateTime now, TimeSpan lifetime, out string raw)
        {
            raw = Convert.ToHexString(RandomNumberGenerator.GetBytes(64));

            RefreshToken entity = new RefreshToken();
            entity.UserId = userId;
            entity.TokenHash = HashToken(raw);
            entity.FamilyId = familyId;
            entity.ExpiresAt = now.Add(lifetime);
            entity.CreatedByIp = ip;
            return entity;
        }

        // Access token + raw refresh token for the client
        private LoginResponse BuildTokenResponse(User user, string rawRefresh, DateTime now)
        {
            List<string> roles = new List<string>();
            foreach (AspNetRole role in user.Roles)
            {
                if (role.Name != null)
                {
                    roles.Add(role.Name);
                }
            }

            AccessToken access = _tokens.Issue(user, roles);

            LoginResponse response = new LoginResponse();
            response.AccessToken = access.Token;
            response.RefreshToken = rawRefresh;
            response.ExpiresInSeconds = (int)(access.ExpiresAt - now).TotalSeconds;
            response.MustChangePassword = user.MustChangePassword;
            return response;
        }

        private static string LockedMessage()
        {
            return Messages.AccountLocked.Replace("{minutes}", LockoutMinutes.ToString());
        }

        // SHA512 as base64 = 88 chars (matches the TokenHash size)
        private static string HashToken(string token)
        {
            byte[] bytes = SHA512.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToBase64String(bytes);
        }
    }
}
