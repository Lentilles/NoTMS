using Aspire.Hosting.Dotnet;
using PathHelper = NoTMS.Deploy.Development.AppHost.Path.PathHelper;

namespace NoTMS.Deploy.Development.AppHost.Extensions;

internal static class ServiceRegisterExtensions
{
    extension(IDistributedApplicationBuilder builder)
    {
        public IResourceBuilder<DotnetProjectResource> AddServiceWithDb(string serviceName, bool waitForDatabase = false)
        {
            var db = builder
                .AddPostgres($"{serviceName}Postgres")
                .AddDatabase($"{serviceName}Db");

            var service = builder.AddService(serviceName).WithReference(db);
            return waitForDatabase ? service.WaitFor(db) : service;
        }


        public IResourceBuilder<DotnetProjectResource> AddService(string serviceName) =>
            builder.AddDotnetProject(serviceName,
                PathHelper.GetNoTmsServiceProjectPath(serviceName));
    }

}
