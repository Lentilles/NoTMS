namespace NoTMS.Gateway.Application.Auth.Login;

public union LoginResult(AuthSession, InvalidCredentials, InvalidAuthRequest, AccessDenied, AuthResourceNotFound);

public sealed record InvalidCredentials;
