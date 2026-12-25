namespace NoTMS.Auth.Application.Sessions;

public sealed record AuthSession(string AccessToken, string RefreshToken)
{
    public override string ToString() => nameof(AuthSession);
}
