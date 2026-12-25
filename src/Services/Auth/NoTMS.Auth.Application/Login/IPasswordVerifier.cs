using NoTMS.Auth.Application.Sessions;

namespace NoTMS.Auth.Application.Login;

public interface IPasswordVerifier
{
    Task<VerifiedUser?> VerifyAsync(string email, string password, CancellationToken cancellationToken);
}
