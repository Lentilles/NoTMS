namespace NoTMS.Gateway.Infrastructure.Auth;

public sealed class InvalidAuthSessionException() : Exception("Auth returned invalid session data.");
