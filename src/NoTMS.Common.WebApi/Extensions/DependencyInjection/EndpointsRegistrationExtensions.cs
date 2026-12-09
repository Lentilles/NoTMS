using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NoTMS.WebApi.Contracts;

namespace NoTMS.WebApi.Extensions.DependencyInjection;

internal static class EndpointsRegistrationExtensions
{
    extension(IServiceCollection services)
    {
        internal IServiceCollection AddEndpoints(params Assembly[] assemblies)
        {
            ServiceDescriptor[] serviceDescriptors = [.. assemblies
                .SelectMany(a => a.GetTypes())
                .Where(type => type is { IsAbstract: false, IsInterface: false } &&
                               type.IsAssignableTo(typeof(IEndpoint)))
                .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))];

            services.TryAddEnumerable(serviceDescriptors);
            
            return services;
        }
    }

    extension(IHost app)
    {
        internal IHost MapEndpoints(IEndpointRouteBuilder endpointRouteBuilder)
        {
            var endpoints = app.Services.GetRequiredService<IEnumerable<IEndpoint>>();
            foreach (var endpoint in endpoints)
            {
                endpoint.MapEndpoint(endpointRouteBuilder);
            }
            
            return app;
        }
    }
}