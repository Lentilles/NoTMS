using System.Reflection;

namespace NoTMS.TestDoc.WebApi;

internal static class AssemblyReference
{
    internal static Assembly[] ApiAssemblies => [Assembly.GetAssembly(typeof(AssemblyReference))!];
}