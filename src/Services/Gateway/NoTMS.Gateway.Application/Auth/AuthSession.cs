namespace NoTMS.Gateway.Application.Auth;

public sealed record AuthSession(string AccessToken, string RefreshToken)
{
    public override string ToString() => nameof(AuthSession);
}
