using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.FluentValidation.Behaviors;

namespace NoTMS.Mediator.FluentValidation.Extensions;

public static class DependencyInjection
{
    public static IServiceCollection AddCqrsFluentValidation(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        if (assemblies.Length == 0)
        {
            throw new ArgumentException("At least one validator assembly is required.", nameof(assemblies));
        }

        services.TryAddEnumerable(ServiceDescriptor.Scoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>)));
        services.AddValidatorsFromAssemblies(assemblies, includeInternalTypes: true);
        return services;
    }
}
