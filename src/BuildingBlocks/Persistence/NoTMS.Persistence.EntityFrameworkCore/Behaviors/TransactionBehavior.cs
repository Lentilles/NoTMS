using NoTMS.Mediator.Abstraction.Pipeline;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Persistence.EntityFrameworkCore.Behaviors;

public sealed class TransactionBehavior<TCommand, TResult>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TCommand, TResult> where TCommand : ITransactionalCommand<TResult>
{
    public async Task<TResult> HandleAsync(TCommand request, RequestHandlerDelegate<TResult> nextBehavior,
        CancellationToken cancellationToken)
    {
        var db = unitOfWork.Context;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        TResult result;

        try
        {
            result = await nextBehavior(cancellationToken);
            if (!TCommand.ShouldCommit(result))
            {
                db.ChangeTracker.Clear();
                return result;
            }

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            db.ChangeTracker.Clear();
            throw;
        }

        await unitOfWork.FlushOutgoingMessagesAsync();
        return result;
    }
}
