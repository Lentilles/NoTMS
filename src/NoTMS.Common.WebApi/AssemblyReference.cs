using System.Reflection;

namespace NoTMS.WebApi;

internal static class AssemblyReference
{
    internal static Assembly[] ApiAssemblies => [Assembly.GetAssembly(typeof(AssemblyReference))!];
}