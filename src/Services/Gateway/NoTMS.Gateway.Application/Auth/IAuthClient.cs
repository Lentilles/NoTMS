using Result;

namespace NoTMS.Gateway.Application.Auth;

public interface IAuthClient
{
    Task<Result<AuthSession>> LoginAsync(string email, string password, CancellationToken cancellationToken);
    Task<bool> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken);
    Task<Result<AuthSession>> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task<AuthenticatedUser?> ValidateTokenAsync(string accessToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}
