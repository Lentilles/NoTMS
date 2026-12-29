using NoTMS.Gateway.Application.Auth.Login;
using NoTMS.Gateway.Application.Auth.Refresh;

namespace NoTMS.Gateway.Application.Auth;

public interface IAuthClient
{
    Task<LoginResult> LoginAsync(string email, string password, CancellationToken cancellationToken);
    Task<bool> RegisterAsync(RegistrationRequest request, CancellationToken cancellationToken);
    Task<RefreshResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task<AuthenticatedUser?> ValidateTokenAsync(string accessToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}
