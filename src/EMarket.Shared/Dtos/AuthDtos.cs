using System.ComponentModel.DataAnnotations;
using EMarket.Shared.Constants;

namespace EMarket.Shared.Dtos
{
    public class RegisterRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        [RegularExpression(ValidationPatterns.FullName, ErrorMessage = Messages.FieldInvalid)]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [MaxLength(150, ErrorMessage = Messages.FieldInvalid)]
        [RegularExpression(ValidationPatterns.Email, ErrorMessage = Messages.FieldInvalid)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [RegularExpression(ValidationPatterns.Phone, ErrorMessage = Messages.FieldInvalid)]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [RegularExpression(ValidationPatterns.Password, ErrorMessage = Messages.FieldInvalid)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [Compare(nameof(Password), ErrorMessage = Messages.PasswordMismatch)]
        public string ConfirmPassword { get; set; } = "";

        // Must be ticked
        [Range(typeof(bool), "true", "true", ErrorMessage = Messages.TermsRequired)]
        public bool AcceptTerms { get; set; }
    }

    public class RegisterResponse
    {
        public string Message { get; set; } = Messages.RegisterSuccess;
    }

    public class LoginRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        public string Password { get; set; } = "";

        // Remember me: refresh token lasts 30 days instead of 1
        public bool RememberMe { get; set; }
    }

    public class LoginResponse
    {
        public string AccessToken { get; set; } = "";
        public string RefreshToken { get; set; } = "";
        public int ExpiresInSeconds { get; set; }
        public bool MustChangePassword { get; set; }
    }

    public class RefreshRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        public string RefreshToken { get; set; } = "";
    }

    public class LogoutRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        public string RefreshToken { get; set; } = "";
    }

    public class VerifyEmailRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        public string Token { get; set; } = "";
    }

    public class ForgotPasswordRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        [MaxLength(150)]
        [RegularExpression(ValidationPatterns.Email, ErrorMessage = Messages.FieldInvalid)]
        public string Email { get; set; } = "";
    }

    public class ResetPasswordRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        public string Token { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [RegularExpression(ValidationPatterns.Password, ErrorMessage = Messages.FieldInvalid)]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [Compare(nameof(NewPassword), ErrorMessage = Messages.PasswordMismatch)]
        public string ConfirmPassword { get; set; } = "";
    }

    public class ChangePasswordRequest
    {
        [Required(ErrorMessage = Messages.FieldRequired)]
        public string OldPassword { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [RegularExpression(ValidationPatterns.Password, ErrorMessage = Messages.FieldInvalid)]
        public string NewPassword { get; set; } = "";

        [Required(ErrorMessage = Messages.FieldRequired)]
        [Compare(nameof(NewPassword), ErrorMessage = Messages.PasswordMismatch)]
        public string ConfirmPassword { get; set; } = "";

        // Current session's refresh token: this session stays signed in
        public string? RefreshToken { get; set; }
    }
}