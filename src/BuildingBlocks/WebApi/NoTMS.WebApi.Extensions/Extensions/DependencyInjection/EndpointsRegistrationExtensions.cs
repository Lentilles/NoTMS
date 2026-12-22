using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NoTMS.WebApi.Extensions.Contracts;

namespace NoTMS.WebApi.Extensions.Extensions.DependencyInjection;

public static class EndpointsRegistrationExtensions
{
    extension(IServiceCollection services)
    {
        public IServiceCollection AddEndpoints(params Assembly[] assemblies)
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
        public IHost MapEndpoints(IEndpointRouteBuilder endpointRouteBuilder)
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