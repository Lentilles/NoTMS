namespace NoTMS.Gateway.Application.Auth;

public sealed record AuthenticatedUser(string UserId, string SessionId, string[] Roles);
