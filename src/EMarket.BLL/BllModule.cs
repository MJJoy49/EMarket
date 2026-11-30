using EMarket.BLL.Email;
using EMarket.BLL.Identity;
using EMarket.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace EMarket.BLL
{
    public static class BllModule
    {
        public static IServiceCollection AddBll(this IServiceCollection services)
        {
            // Password hasher
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

            // Email
            services.AddScoped<IEmailSender, SmtpEmailSender>();

            // Auth
            services.AddScoped<AdminSeeder>();
            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IAuthEmailSender, AuthEmailSender>();

            return services;
        }
    }
}
