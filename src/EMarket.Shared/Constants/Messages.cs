using System;
using System.Collections.Generic;
using System.Text;

namespace EMarket.Shared.Constants
{
    public static class Messages
    {
        // Common (MSG-03, MSG-04, MSG-29, MSG-30, MSG-32)
        public const string FieldRequired = "This field is required.";
        public const string FieldInvalid = "This value is not valid. Please check it.";
        public const string NotAllowed = "You are not allowed to do this.";
        public const string NotFound = "We could not find what you asked for.";
        public const string TooManyRequests = "Too many requests. Please wait and try again.";

        // Account (MSG-01, 02, 05, 06, 07, 08, 09, 10, 11, 33, 34)
        public const string RegisterSuccess = "Registration done. Please check your email to verify your account.";
        public const string EmailTaken = "This email is already registered.";
        public const string InvalidCredentials = "Email or password is wrong.";
        public const string AccountLocked = "Too many failed tries. This account is locked for {minutes} minutes.";
        public const string AccountBlocked = "This account is blocked. Please contact support.";
        public const string InvalidLink = "This link is not valid or has expired.";
        public const string WrongOldPassword = "The old password is wrong.";
        public const string ResetLinkSent = "If this email is registered, a reset link has been sent.";
        public const string Saved = "Saved successfully.";
        public const string VerifyEmailFirst = "Please verify your email first.";
        public const string TooManyLinks = "Too many requests for a new link. Try again in an hour.";

        // Not in SRS list
        public const string PasswordMismatch = "Password and Confirm password do not match.";
        public const string PasswordCommon = "This password is too common. Please choose another one.";
        public const string TermsRequired = "You must accept the terms.";
        public const string InvalidRefreshToken = "Refresh token is not valid.";
    }
}
