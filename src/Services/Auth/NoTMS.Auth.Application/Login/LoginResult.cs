using NoTMS.Auth.Application.Sessions;

namespace NoTMS.Auth.Application.Login;

public union LoginResult(AuthSession, InvalidCredentials, UserBlocked);

public sealed record InvalidCredentials;
public sealed record UserBlocked(DateTimeOffset Until);
