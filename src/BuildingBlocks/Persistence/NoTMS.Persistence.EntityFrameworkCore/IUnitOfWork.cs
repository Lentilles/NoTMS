using Microsoft.EntityFrameworkCore;

namespace NoTMS.Persistence.EntityFrameworkCore;

public interface IUnitOfWork
{
    DbContext Context { get; }
    Task FlushOutgoingMessagesAsync();
}
