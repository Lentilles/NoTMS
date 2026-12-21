namespace NoTMS.Deploy.Development.AppHost.Path;

internal static class PathHelper
{
    private const string NoTmsTag = "NoTMS";
    private const string WebApiTag = "WebApi";
    
    public static string GetDotnetServiceProjectPath(string projectName)
    {
        return System.IO.Path.Combine("..", "Services", projectName, $"{projectName}.csproj");
    }

    public static string GetNoTMSServiceProjectPath(string serviceName)
        => GetDotnetServiceProjectPath($"{NoTmsTag}.{serviceName}.{WebApiTag}");
}