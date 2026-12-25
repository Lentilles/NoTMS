using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoTMS.Mediator.Abstraction.Dispatcher;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.Scrutor.Behaviors;
using NoTMS.Mediator.Scrutor.Dispatching;
using Scrutor;

namespace NoTMS.Mediator.Scrutor.Extensions;

public static class DependencyInjection
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddCqrs(params Assembly[] assemblies)
        {
            ArgumentNullException.ThrowIfNull(assemblies);
            if (assemblies.Length == 0)
            {
                throw new ArgumentException("At least one handler assembly is required.", nameof(assemblies));
            }

            services.AddLogging();
            services.TryAddScoped<RequestDispatcher>();
            services.TryAddScoped<ICommandDispatcher>(provider => provider.GetRequiredService<RequestDispatcher>());
            services.TryAddScoped<IQueryDispatcher>(provider => provider.GetRequiredService<RequestDispatcher>());
            services.TryAddScoped(typeof(RequestPipeline<,>));
            services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>)));
            services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(PerformanceBehavior<,>)));

            services.Scan(scan => scan.FromAssemblies(assemblies)
                .AddClasses(classes => classes.AssignableTo(typeof(ICommandHandler<,>)), publicOnly: false)
                .UsingRegistrationStrategy(RegistrationStrategy.Throw)
                .As(type => type.GetInterfaces().Where(IsCommandHandler))
                .WithScopedLifetime()
                .AddClasses(classes => classes.AssignableTo(typeof(IQueryHandler<,>)), publicOnly: false)
                .UsingRegistrationStrategy(RegistrationStrategy.Throw)
                .As(type => type.GetInterfaces().Where(IsQueryHandler))
                .WithScopedLifetime());

            return services;
        }
    }

    private static bool IsCommandHandler(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICommandHandler<,>);
    private static bool IsQueryHandler(Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IQueryHandler<,>);
}
