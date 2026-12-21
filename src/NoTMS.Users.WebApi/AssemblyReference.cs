using System.Reflection;

namespace NoTMS.Users.WebApi;

internal static class AssemblyReference
{
    internal static Assembly[] ApiAssemblies => [Assembly.GetAssembly(typeof(AssemblyReference))!];
}