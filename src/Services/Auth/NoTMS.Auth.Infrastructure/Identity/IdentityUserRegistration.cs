using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using NoTMS.Auth.Application.Register;
using NoTMS.Auth.Infrastructure.Data;
using Npgsql;

namespace NoTMS.Auth.Infrastructure.Identity;

internal sealed class IdentityUserRegistration(
    AuthDbContext db,
    UserManager<IdentityUser> users,
    IIntegrationEventPublisher publisher,
    IDbContextOutbox<AuthDbContext> outbox) : IUserRegistration

internal sealed class IdentityUserRegistration(
    AuthDbContext db, UserManager<IdentityUser> users) : IUserRegistration
{
    public async Task<bool> RegisterAsync(RegisterCommand request, CancellationToken cancellationToken)
    {
        //TODO: Подтверждать владение почтой до регистрации
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = new IdentityUser { Email = request.Email, UserName = request.Email };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, request.Password);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "EmailIndex" or "UserNameIndex" })
        {
            // Another registration can commit between Identity's uniqueness check and the insert.
            return true;
        }

        if (!result.Succeeded)
        {
            return result.Errors.All(error => error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                or nameof(IdentityErrorDescriber.DuplicateUserName));
        }

        db.UserClaims.AddRange(
            new IdentityUserClaim<string> { UserId = user.Id, ClaimType = ClaimTypes.GivenName, ClaimValue = request.FirstName },
            new IdentityUserClaim<string> { UserId = user.Id, ClaimType = ClaimTypes.Surname, ClaimValue = request.LastName });
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
