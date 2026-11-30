using System;
using System.Collections.Generic;
using System.Text;

namespace EMarket.BLL.Common
{
    public class JwtSettings
    {
        public string Issuer { get; set; } = "";
        public string Audience { get; set; } = "";
        public string Key { get; set; } = "";
        public int AccessTokenMinutes { get; set; } = 15;
        public int RefreshTokenDays { get; set; } = 1;       // normal login
        public int RememberMeDays { get; set; } = 30;        // Remember me ticked
    }
}
