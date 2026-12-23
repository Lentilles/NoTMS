using System;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace NoTMS.Auth.Infrastructure.Extensions;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddDatabase(IConfiguration configuration)
        {
            services.AddNpgsql<IdentityDbContext>(configuration.GetConnectionString("AuthDb"));

            return services;
        }

        public IServiceCollection AddIdentityServices()
        {
            services.AddIdentityCore<IdentityUser>()
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<IdentityDbContext>();

            return services;
        }

        public IServiceCollection AddJwtConfiguration(IConfiguration configuration)
        {
            var jwt = configuration.GetRequiredSection("Jwt");

            var issuer = jwt["Issuer"]
                         ?? throw new InvalidOperationException("Не задан Jwt:Issuer.");

            var audience = jwt["Audience"]
                           ?? throw new InvalidOperationException("Не задан Jwt:Audience.");

            var publicKeyPem = jwt["PublicKeyPem"]
                               ?? throw new InvalidOperationException("Не задан Jwt:PublicKeyPem.");

            using var rsa = RSA.Create();
            rsa.ImportFromPem(publicKeyPem);
            var signingKey = new RsaSecurityKey(rsa.ExportParameters(false));
            
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = issuer,
                        ValidateAudience = true,
                        ValidAudience = audience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = signingKey,
                        ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
                    };
                });

            return services;
        }
    }
}
