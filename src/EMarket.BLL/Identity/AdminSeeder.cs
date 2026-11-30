using System.Security.Cryptography;
using EMarket.DAL.Data;
using EMarket.Domain.Entities;
using EMarket.Shared.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EMarket.BLL.Identity
{
    // Creates the first admin when there is none
    public class AdminSeeder
    {
        private const string AdminEmail = "admin@emarket.local";

        private readonly AppDbContext _db;
        private readonly IPasswordHasher<User> _hasher;
        private readonly ILogger<AdminSeeder> _logger;

        public AdminSeeder(AppDbContext db, IPasswordHasher<User> hasher, ILogger<AdminSeeder> logger)
        {
            _db = db;
            _hasher = hasher;
            _logger = logger;
        }

        public async Task SeedAsync(CancellationToken ct = default)
        {
            string adminRoleName = Roles.Admin.ToUpperInvariant();

            // Already have an admin: nothing to do
            bool hasAdmin = await _db.Users.AnyAsync(u => u.Roles.Any(r => r.NormalizedName == adminRoleName), ct);
            if (hasAdmin)
            {
                return;
            }

            AspNetRole? role = await _db.AspNetRoles.FirstOrDefaultAsync(r => r.NormalizedName == adminRoleName, ct);
            if (role == null)
            {
                _logger.LogError("Admin role is missing in the database. First admin was not created.");
                return;
            }

            string password = NewPassword();

            User user = new User();
            user.FullName = "Administrator";
            user.Email = AdminEmail;
            user.Phone = "01700000000";
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.Status = "Active";
            user.EmailConfirmed = true;
            user.MustChangePassword = true;   // must change at first login
            user.PasswordHash = _hasher.HashPassword(user, password);
            user.Roles.Add(role);

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            // Shown once, never saved anywhere
            _logger.LogWarning("FIRST ADMIN CREATED. Email: {Email}  Password: {Password}  (shown only once)", AdminEmail, password);
        }

        // 16 chars with upper, lower and a digit (passes the password rule)
        private static string NewPassword()
        {
            string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
            string lower = "abcdefghijkmnopqrstuvwxyz";
            string digits = "23456789";
            string all = upper + lower + digits;

            List<char> chars = new List<char>();
            chars.Add(Pick(upper));
            chars.Add(Pick(lower));
            chars.Add(Pick(digits));
            while (chars.Count < 16)
            {
                chars.Add(Pick(all));
            }

            // Shuffle so the first 3 are not always upper, lower, digit
            for (int i = chars.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                char temp = chars[i];
                chars[i] = chars[j];
                chars[j] = temp;
            }

            return new string(chars.ToArray());
        }

        private static char Pick(string set)
        {
            return set[RandomNumberGenerator.GetInt32(set.Length)];
        }
    }
}
