using NoTMS.Libraries.Exceptions;

namespace Result;

public union Result<T>(T, Error) where T : notnull
{
    public Result<T> OnSuccess(Func<T, T> onSuccess) =>
        this switch
        {
            T value => onSuccess(value),
            Error error => error,
            null => throw UninitializedUnionException.For<Result<T>>()
        };

    public Result<T> OnFailure(Func<Error, Error> onFailure) =>
        this switch
        {
            T value => value,
            Error error => onFailure(error),
            null => throw UninitializedUnionException.For<Result<T>>()
        };
}

public closed class Error(string message)
{
    protected abstract string Code { get; }

    protected string Message { get; } = message;

    public static implicit operator string(Error error) => $"{error.Code.ToUpperInvariant()}_{error.Message.ToUpperInvariant()}";
}

public sealed class ValidationError(string message) : Error(message)
{
    protected override string Code => "VALIDATION";
}

public sealed class ConflictError(string message) : Error(message)
{
    protected override string Code => "CONFLICT";
}

public sealed class NotFoundError(string message) : Error(message)
{
    protected override string Code => "NOTFOUND";
}

public sealed class ForbiddenError(string message) : Error(message)
{
    protected override string Code => "FORBIDDEN";
}

public sealed class UnauthorizedError(string message) : Error(message)
{
    protected override string Code => "UNAUTHORIZED";
}
