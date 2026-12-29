using System;
using System.Linq;
using System.Threading.Tasks;
using BuildingBlocks.Messaging.Abstraction.Events;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NoTMS.Auth.Application.Login;
using NoTMS.Auth.Application.Register;
using NoTMS.Auth.Application.Sessions;
using NoTMS.Auth.Contracts.Events;
using NoTMS.Auth.Contracts.Topics;
using NoTMS.Auth.Infrastructure.Data;
using NoTMS.Auth.Infrastructure.Identity;
using NoTMS.Auth.Infrastructure.Sessions;
using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Messaging.Kafka.Events;
using NoTMS.Messaging.Kafka.Extensions;
using NoTMS.Messaging.Postgres.Extensions;
using NoTMS.Persistence.EntityFrameworkCore;
using NoTMS.Persistence.EntityFrameworkCore.Behaviors;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Kafka;

namespace NoTMS.Auth.Infrastructure.Extensions;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddAuthInfrastructure(IConfiguration configuration)
        {
            services.AddDbContextWithWolverineIntegration<AuthDbContext>(
                options => options.UseNpgsql(configuration.GetDbConnectionString()), "wolverine");
            services.AddScoped<IUnitOfWork, AuthUnitOfWork>();
            services.AddScoped(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));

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

        public IServiceCollection AddMessaging(IConfiguration configuration)
        {
            services.AddWolverine(options =>
            {
                options.UseKafkaUsingNamedConnection("NoTmsBroker");

                options.UsePostgresPersistence(
                    configuration.GetDbConnectionString());

                options.PublishToKafka<UserRegisteredEvent, UserRegisteredTopic>();
            });

            services.AddScoped<IIntegrationEventPublisher>(provider =>
                new KafkaIntegrationEventPublisher(
                    provider.GetRequiredService<IDbContextOutbox<AuthDbContext>>()));

            return services;
        }
    }

    extension(IConfiguration configuration)
    {
        private string GetDbConnectionString() =>
            configuration.GetConnectionString("AuthDb")
                ?? throw new InvalidOperationException("ConnectionStrings:AuthDb is required.");
    }

    extension(IServiceProvider services)
    {
        public async Task InitializeAuthAsync(bool development)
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


}
