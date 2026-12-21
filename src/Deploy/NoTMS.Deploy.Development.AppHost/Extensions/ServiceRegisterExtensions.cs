using Aspire.Hosting.Dotnet;
using PathHelper = NoTMS.Deploy.Development.AppHost.Path.PathHelper;

namespace NoTMS.Deploy.Development.AppHost.Extensions;

internal static class ServiceRegisterExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        public IResourceBuilder<DotnetProjectResource> AddServiceWithDb(string serviceName)
        {
            var db = builder.AddPostgres($"{serviceName}Db");

            return builder.AddDotnetProject(serviceName,
                    PathHelper.GetNoTMSServiceProjectPath(serviceName))
                .WithReference(db);
        }
    }
}