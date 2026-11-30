using EMarket.Domain.Entities;

namespace EMarket.BLL.Identity
{
    // Token text and its expiry time
    public class AccessToken
    {
        public string Token { get; set; }
        public DateTime ExpiresAt { get; set; }

        public AccessToken(string token, DateTime expiresAt)
        {
            Token = token;
            ExpiresAt = expiresAt;
        }
    }

    // Implemented in Api (BLL must not know about Api)
    public interface IAccessTokenIssuer
    {
        AccessToken Issue(User user, IEnumerable<string> roles);
    }
}
