namespace NoTMS.Mediator.Abstraction.Requests;

public interface ITransactionalCommand<TResult> : ICommand<TResult>
{
    static abstract bool ShouldCommit(TResult result);
}
