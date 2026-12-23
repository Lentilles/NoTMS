using Aspire.Hosting.Dotnet;
using PathHelper = NoTMS.Deploy.Development.AppHost.Path.PathHelper;

namespace NoTMS.Deploy.Development.AppHost.Extensions;

internal static class ServiceRegisterExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        public IResourceBuilder<DotnetProjectResource> AddServiceWithDb(string serviceName)
        {
            var db = builder
                .AddPostgres($"{serviceName}Postgres")
                .AddDatabase($"{serviceName}Db");

            return builder.AddDotnetProject(serviceName,
                    PathHelper.GetNoTmsServiceProjectPath(serviceName))
                .WithReference(db);
        }
        
        
        public IResourceBuilder<DotnetProjectResource> AddService(string serviceName)
        {
            return builder.AddDotnetProject(serviceName,
                PathHelper.GetNoTmsServiceProjectPath(serviceName));
        }
    }
    
}