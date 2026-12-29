namespace NoTMS.Gateway.Application.Auth.Refresh;

public union RefreshResult(AuthSession, InvalidRefreshToken, InvalidAuthRequest, AccessDenied, AuthResourceNotFound);

public sealed record InvalidRefreshToken;
