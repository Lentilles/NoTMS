namespace NoTMS.Auth.Application.Sessions;

public union RefreshResult(AuthSession, InvalidRefreshToken, RefreshTokenExpired, RefreshTokenReused);

public sealed record InvalidRefreshToken;
public sealed record RefreshTokenExpired;
public sealed record RefreshTokenReused;
