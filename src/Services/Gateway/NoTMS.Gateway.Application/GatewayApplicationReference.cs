using System.Reflection;

namespace NoTMS.Gateway.Application;

public static class GatewayApplicationReference
{
    public static Assembly Assembly => typeof(GatewayApplicationReference).Assembly;
}
