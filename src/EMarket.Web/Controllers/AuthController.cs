using System.Security.Claims;
using EMarket.Shared.Constants;
using EMarket.Shared.Dtos;
using EMarket.Web.Clients;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace EMarket.Web.Controllers
{
    // Login, register and the other popups. Each action calls the API.
    public class AuthController : Controller
    {
        private readonly ApiClient _api;

        public AuthController(ApiClient api)
        {
            _api = api;
        }

        // ---------- Log in ----------

        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginRequest request)
        {
            ViewData["login_Email"] = request.Email;

            if (!ModelState.IsValid)
            {
                return ShowPopup("loginModal", FirstError(), true);
            }

            ApiResult result = await _api.PostAsync("auth/login", request, null);
            if (!result.Ok)
            {
                return ShowPopup("loginModal", result.Message, true);
            }

            LoginResponse? tokens = _api.ReadLogin(result);
            if (tokens == null)
            {
                return ShowPopup("loginModal", "Something went wrong.", true);
            }

            await SignInAsync(request.Email, tokens, request.RememberMe);

            // First login of the admin: must change the password
            if (tokens.MustChangePassword)
            {
                TempData["OpenModal"] = "changeModal";
                TempData["Message"] = "Please change your password.";
            }
            return Redirect("/");
        }

        // ---------- Log out ----------

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            string? refreshToken = await HttpContext.GetTokenAsync("refresh_token");
            if (refreshToken != null)
            {
                LogoutRequest request = new LogoutRequest();
                request.RefreshToken = refreshToken;
                await _api.PostAsync("auth/logout", request, null);
            }

            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Redirect("/");
        }

        // ---------- Register ----------

        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterRequest request)
        {
            ViewData["reg_FullName"] = request.FullName;
            ViewData["reg_Email"] = request.Email;
            ViewData["reg_Phone"] = request.Phone;

            if (!ModelState.IsValid)
            {
                return ShowPopup("registerModal", FirstError(), true);
            }

            ApiResult result = await _api.PostAsync("auth/register", request, null);
            if (!result.Ok)
            {
                return ShowPopup("registerModal", result.Message, true);
            }

            // Done: clear the fields and show the success message
            ViewData.Remove("reg_FullName");
            ViewData.Remove("reg_Email");
            ViewData.Remove("reg_Phone");
            return ShowPopup("registerModal", Messages.RegisterSuccess, false);
        }

        // ---------- Verify email (link from the email) ----------

        [HttpGet("verify-email")]
        public async Task<IActionResult> VerifyEmail(string? token)
        {
            VerifyEmailRequest request = new VerifyEmailRequest();
            if (token != null)
            {
                request.Token = token;
            }

            ApiResult result = await _api.PostAsync("auth/verify-email", request, null);
            ViewData["VerifyOk"] = result.Ok;
            return ShowPopup("verifyModal", null, false);
        }

        // ---------- Forgot password ----------

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
        {
            ViewData["forgot_Email"] = request.Email;

            if (!ModelState.IsValid)
            {
                return ShowPopup("forgotModal", FirstError(), true);
            }

            ApiResult result = await _api.PostAsync("auth/forgot-password", request, null);
            if (!result.Ok)
            {
                return ShowPopup("forgotModal", result.Message, true);
            }

            ViewData.Remove("forgot_Email");
            return ShowPopup("forgotModal", Messages.ResetLinkSent, false);
        }

        // ---------- Reset password (link from the email) ----------

        [HttpGet("reset-password")]
        public IActionResult ResetPasswordPage(string? token)
        {
            ViewData["Token"] = token;
            return ShowPopup("resetModal", null, false);
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword(ResetPasswordRequest request)
        {
            ViewData["Token"] = request.Token;

            if (!ModelState.IsValid)
            {
                return ShowPopup("resetModal", FirstError(), true);
            }

            ApiResult result = await _api.PostAsync("auth/reset-password", request, null);
            if (!result.Ok)
            {
                return ShowPopup("resetModal", result.Message, true);
            }

            // Done: go to the home page and open the login popup
            TempData["OpenModal"] = "loginModal";
            TempData["Message"] = "Password changed. Please log in.";
            return Redirect("/");
        }

        // ---------- Change password (signed in) ----------

        [HttpGet("change-password")]
        public IActionResult ChangePasswordPage()
        {
            if (!IsSignedIn())
            {
                return ShowPopup("loginModal", "Please log in first.", true);
            }
            return ShowPopup("changeModal", null, false);
        }

        [HttpPost("change-password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
        {
            if (!IsSignedIn())
            {
                return ShowPopup("loginModal", "Please log in first.", true);
            }

            if (!ModelState.IsValid)
            {
                return ShowPopup("changeModal", FirstError(), true);
            }

            string? accessToken = await HttpContext.GetTokenAsync("access_token");
            string? refreshToken = await HttpContext.GetTokenAsync("refresh_token");
            request.RefreshToken = refreshToken;

            ApiResult result = await _api.PostAsync("auth/change-password", request, accessToken);

            // Access token is short (15 minutes): get a new one and try once more
            if (result.StatusCode == 401)
            {
                LoginResponse? fresh = await RefreshAsync(refreshToken);
                if (fresh == null)
                {
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return ShowPopup("loginModal", "Your login has expired. Please log in again.", true);
                }

                request.RefreshToken = fresh.RefreshToken;
                result = await _api.PostAsync("auth/change-password", request, fresh.AccessToken);
            }

            if (!result.Ok)
            {
                return ShowPopup("changeModal", result.Message, true);
            }

            // Done: close the popup and show a small message
            TempData["Toast"] = "Password changed successfully.";
            return Redirect("/");
        }

        // ---------- Resend verification email (signed in) ----------

        [HttpPost("resend-verification")]
        public async Task<IActionResult> ResendVerification()
        {
            if (!IsSignedIn())
            {
                return ShowPopup("loginModal", "Please log in first.", true);
            }

            string? accessToken = await HttpContext.GetTokenAsync("access_token");
            string? refreshToken = await HttpContext.GetTokenAsync("refresh_token");

            ApiResult result = await _api.PostAsync("auth/resend-verification", new object(), accessToken);

            // Access token is short (15 minutes): get a new one and try once more
            if (result.StatusCode == 401)
            {
                LoginResponse? fresh = await RefreshAsync(refreshToken);
                if (fresh == null)
                {
                    await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return ShowPopup("loginModal", "Your login has expired. Please log in again.", true);
                }
                result = await _api.PostAsync("auth/resend-verification", new object(), fresh.AccessToken);
            }

            if (result.Ok)
            {
                TempData["Toast"] = "Verification email sent. Please check your inbox.";
            }
            else
            {
                TempData["Toast"] = result.Message;
            }
            return Redirect("/");
        }

        // ---------- Small helpers ----------

        // Show the home page with one popup open
        private IActionResult ShowPopup(string modal, string? message, bool isError)
        {
            ViewData["OpenModal"] = modal;
            ViewData["Message"] = message;
            ViewData["IsError"] = isError;
            return View("~/Views/Home/Index.cshtml");
        }

        // First error from the form check (DataAnnotations), with a clear reason
        private string FirstError()
        {
            foreach (KeyValuePair<string, ModelStateEntry?> item in ModelState)
            {
                if (item.Value == null)
                {
                    continue;
                }

                foreach (ModelError error in item.Value.Errors)
                {
                    // "This field is required." -> say which field
                    if (error.ErrorMessage == Messages.FieldRequired)
                    {
                        return GetLabel(item.Key) + " is required.";
                    }

                    // "This value is not valid." -> say the rule
                    if (error.ErrorMessage == Messages.FieldInvalid)
                    {
                        return GetRule(item.Key);
                    }

                    return error.ErrorMessage;
                }
            }
            return Messages.FieldInvalid;
        }

        // Field name for the message
        private string GetLabel(string field)
        {
            if (field == "FullName") return "Full name";
            if (field == "Email") return "Email";
            if (field == "Phone") return "Mobile";
            if (field == "Password") return "Password";
            if (field == "ConfirmPassword") return "Confirm password";
            if (field == "OldPassword") return "Current password";
            if (field == "NewPassword") return "New password";
            return "This field";
        }

        // The rule of each field, so the user knows what to fix
        private string GetRule(string field)
        {
            if (field == "FullName")
            {
                return "Full name: use 2 to 100 letters (spaces, dots, hyphens and apostrophes are ok).";
            }
            if (field == "Email")
            {
                return "Email: enter a valid email, like name@example.com.";
            }
            if (field == "Phone")
            {
                return "Mobile: 11 digits, starts with 01, third digit 3 to 9 (example 01712345678).";
            }
            if (field == "Password" || field == "NewPassword")
            {
                return GetLabel(field) + ": 8 to 64 characters, with 1 uppercase letter, 1 lowercase letter and 1 number.";
            }
            return GetLabel(field) + " is not valid.";
        }

        private bool IsSignedIn()
        {
            return User.Identity != null && User.Identity.IsAuthenticated;
        }

        // Save the sign-in in an encrypted HttpOnly cookie. The tokens stay inside it.
        private async Task SignInAsync(string email, LoginResponse tokens, bool remember)
        {
            List<Claim> claims = new List<Claim>();
            claims.Add(new Claim(ClaimTypes.Name, email));

            ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            ClaimsPrincipal principal = new ClaimsPrincipal(identity);

            AuthenticationProperties properties = new AuthenticationProperties();
            properties.IsPersistent = remember;

            AuthenticationToken access = new AuthenticationToken();
            access.Name = "access_token";
            access.Value = tokens.AccessToken;

            AuthenticationToken refresh = new AuthenticationToken();
            refresh.Name = "refresh_token";
            refresh.Value = tokens.RefreshToken;

            List<AuthenticationToken> saved = new List<AuthenticationToken>();
            saved.Add(access);
            saved.Add(refresh);
            properties.StoreTokens(saved);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
        }

        // Swap the refresh token for a new pair and update the cookie
        private async Task<LoginResponse?> RefreshAsync(string? refreshToken)
        {
            if (refreshToken == null)
            {
                return null;
            }

            RefreshRequest request = new RefreshRequest();
            request.RefreshToken = refreshToken;

            ApiResult result = await _api.PostAsync("auth/refresh", request, null);
            if (!result.Ok)
            {
                return null;
            }

            LoginResponse? tokens = _api.ReadLogin(result);
            if (tokens == null)
            {
                return null;
            }

            AuthenticateResult current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            bool remember = false;
            if (current.Properties != null)
            {
                remember = current.Properties.IsPersistent;
            }

            string email = "";
            if (User.Identity != null && User.Identity.Name != null)
            {
                email = User.Identity.Name;
            }
            await SignInAsync(email, tokens, remember);
            return tokens;
        }
    }
}
