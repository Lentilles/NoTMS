using System.Reflection;

namespace NoTMS.Gateway.Application;

public static class GatewayApplicationReference
{
    public static Assembly Assembly => Assembly.GetAssembly(typeof(GatewayApplicationReference))!;
}
