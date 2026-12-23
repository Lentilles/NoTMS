using System.Net;
using NoTMS.Libraries.Exceptions;
using Result;

namespace NoTMS.WebApi.Extensions.Extensions.Result;

public static class ResultHttpErrorExtensions
{
    extension<T>(Result<T> result) where T : notnull
    {
        public HttpStatusCode? GetCodeFromError() =>
            result switch
            {
                ConflictError conflictError => HttpStatusCode.Conflict,
                ForbiddenError forbiddenError => HttpStatusCode.Forbidden,
                NotFoundError notFoundError => HttpStatusCode.NotFound,
                UnauthorizedError unauthorizedError => HttpStatusCode.Unauthorized,
                ValidationError validationError => HttpStatusCode.UnprocessableContent,
                T unknown => null,
                null => throw UninitializedUnionException.For<Result<T>>()
            };
    }
}
