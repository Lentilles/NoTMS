using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NoTMS.Persistence.EntityFrameworkCore;
using Wolverine.EntityFrameworkCore;

namespace NoTMS.Auth.Infrastructure.Data;

internal sealed class AuthUnitOfWork(IDbContextOutbox<AuthDbContext> outbox) : IUnitOfWork
{
    public DbContext Context => outbox.DbContext;
    public Task FlushOutgoingMessagesAsync() => outbox.FlushOutgoingMessagesAsync();
}
