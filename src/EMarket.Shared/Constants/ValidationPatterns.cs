using System;
using System.Collections.Generic;
using System.Text;

namespace EMarket.Shared.Constants
{
    public static class ValidationPatterns
    {
        public const string Email = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";

        // 11 digits, starts with 01, third digit 3-9 (SRS 3.6.3)
        public const string Phone = @"^01[3-9]\d{8}$";

        // 2-100 letters, spaces, dots, hyphens, apostrophes (Bangla letters ok)
        public const string FullName = @"^[\p{L}\p{M}][\p{L}\p{M} .'-]{1,99}$";

        // 8-64 chars, 1 upper, 1 lower, 1 digit
        public const string Password = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,64}$";
    }
}
