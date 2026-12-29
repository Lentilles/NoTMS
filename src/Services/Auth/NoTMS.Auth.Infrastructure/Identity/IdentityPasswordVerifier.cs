using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using NoTMS.Auth.Application.Login;
using NoTMS.Auth.Application.Sessions;

namespace NoTMS.Auth.Infrastructure.Identity;

internal sealed class IdentityPasswordVerifier(
    UserManager<IdentityUser> users,
    SignInManager<IdentityUser> signInManager) : IPasswordVerifier
{
    public async Task<CredentialVerificationResult> VerifyAsync(string email, string password, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            _ = users.PasswordHasher.HashPassword(new IdentityUser(), password);
            return new InvalidCredentials();
        }

        cancellationToken.ThrowIfCancellationRequested();
        var result = await signInManager.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);

        if (result.IsLockedOut && user.LockoutEnd is { } until)
        {
            return new UserBlocked(until);
        }

        return result.Succeeded &&
               user is { TwoFactorEnabled: false, SecurityStamp: { } stamp }
            ? new VerifiedUser(user.Id, stamp)
            : new InvalidCredentials();
    }
}
