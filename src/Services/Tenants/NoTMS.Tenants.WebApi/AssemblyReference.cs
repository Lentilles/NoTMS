using System.Reflection;

namespace NoTMS.Tenants.WebApi;

internal static class AssemblyReference
{
    internal static Assembly[] ApiAssemblies => [Assembly.GetAssembly(typeof(AssemblyReference))!];
}