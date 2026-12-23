namespace NoTMS.Deploy.Development.AppHost.Path;

internal static class PathHelper
{
    private const string NoTmsTag = "NoTMS";
    private const string WebApiTag = "WebApi";

    private static string GetProjectName(string serviceName) => $"{NoTmsTag}.{serviceName}.{WebApiTag}";
    
    public static string GetNoTmsServiceProjectPath(string serviceName)
    {
        return System.IO.Path.Combine("..", "..", "Services",
            serviceName, GetProjectName(serviceName), $"{GetProjectName(serviceName)}.csproj");
    }
}