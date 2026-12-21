using System.Reflection;

namespace NoTMS.Comments.WebApi;

internal static class AssemblyReference
{
    internal static Assembly[] ApiAssemblies => [Assembly.GetAssembly(typeof(AssemblyReference))!];
}