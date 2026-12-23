using System.Runtime.CompilerServices;

namespace NoTMS.Libraries.Exceptions;

public sealed class UninitializedUnionException : InvalidOperationException
{
    private UninitializedUnionException(Type unionType)
        : base($"Union '{unionType}' has not been initialized.")
    {
        UnionType = unionType;
    }

    public Type UnionType { get; }

    public static UninitializedUnionException For<TUnion>() where TUnion : IUnion =>
        new(typeof(TUnion));
}
