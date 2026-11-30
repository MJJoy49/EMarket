using System.Security.Claims;
using System.Text;
using EMarket.BLL.Common;
using EMarket.BLL.Identity;
using EMarket.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EMarket.Api.Infrastructure
{
    // Makes the JWT access token
    public class JwtAccessTokenIssuer : IAccessTokenIssuer
    {
        private readonly JwtSettings _jwt;

        public JwtAccessTokenIssuer(IOptions<JwtSettings> options)
        {
            _jwt = options.Value;
        }

        public AccessToken Issue(User user, IEnumerable<string> roles)
        {
            DateTime expires = DateTime.UtcNow.AddMinutes(_jwt.AccessTokenMinutes);

            // Claims inside the token
            List<Claim> claims = new List<Claim>();
            claims.Add(new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()));
            claims.Add(new Claim(JwtRegisteredClaimNames.Email, user.Email));
            claims.Add(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()));
            claims.Add(new Claim("sstamp", user.SecurityStamp));
            foreach (string role in roles)
            {
                claims.Add(new Claim("role", role));
            }

            // Sign the token
            SymmetricSecurityKey key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
            SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor();
            descriptor.Subject = new ClaimsIdentity(claims);
            descriptor.Expires = expires;
            descriptor.Issuer = _jwt.Issuer;
            descriptor.Audience = _jwt.Audience;
            descriptor.SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            string token = new JsonWebTokenHandler().CreateToken(descriptor);
            return new AccessToken(token, expires);
        }
    }
}
