using NoTMS.Auth.Application.Sessions;

namespace NoTMS.Auth.Application.Login;

public union CredentialVerificationResult(VerifiedUser, InvalidCredentials, UserBlocked);

public interface IPasswordVerifier
{
    Task<CredentialVerificationResult> VerifyAsync(string email, string password, CancellationToken cancellationToken);
}
