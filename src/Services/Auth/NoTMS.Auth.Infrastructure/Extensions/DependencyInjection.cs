using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NoTMS.Auth.Application.Login;
using NoTMS.Auth.Application.Register;
using NoTMS.Auth.Application.Sessions;
using NoTMS.Auth.Infrastructure.Data;
using NoTMS.Auth.Infrastructure.Identity;
using NoTMS.Auth.Infrastructure.Sessions;

namespace NoTMS.Auth.Infrastructure.Extensions;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAuthInfrastructure(IConfiguration configuration)
        {
            services.AddDbContext<AuthDbContext>(options =>
                options.UseNpgsql(configuration.GetConnectionString("AuthDb")
                    ?? throw new InvalidOperationException("ConnectionStrings:AuthDb is required.")));

            services.AddAuthentication();
            services.AddIdentityCore<IdentityUser>(options => options.User.RequireUniqueEmail = true)
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<AuthDbContext>()
                .AddSignInManager();

            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<SessionSettings>();
            services.AddScoped<IUserRegistration, IdentityUserRegistration>();
            services.AddScoped<IPasswordVerifier, IdentityPasswordVerifier>();
            services.AddScoped<ISessionStore, OpaqueSessionStore>();
            services.AddHostedService<ExpiredSessionCleanupService>();
            return services;
        }
    }

    public static async Task InitializeAuthAsync(this IServiceProvider services, bool development)
    {
        _ = services.GetRequiredService<SessionSettings>();
        if (!development)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        await provider.GetRequiredService<AuthDbContext>().Database.MigrateAsync();

        var seed = provider.GetRequiredService<IConfiguration>().GetSection("DevelopmentUser");
        if (!seed.Exists())
        {
            return;
        }

        string email = seed.GetRequiredSection("Email").Value!;
        var users = provider.GetRequiredService<UserManager<IdentityUser>>();
        if (await users.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var result = await users.CreateAsync(new IdentityUser { Email = email, UserName = email },
            seed.GetRequiredSection("Password").Value!);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }
}
