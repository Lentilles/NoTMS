using System.Buffers.Text;

namespace NoTMS.Gateway.Application.Auth;

public static class OpaqueTokenFormat
{
    private const int TokenByteCount = 32;
    private static readonly int TokenLength = Base64Url.GetEncodedLength(TokenByteCount);

    public static bool IsValid(string? token) =>
        token?.Length == TokenLength &&
        Base64Url.IsValid(token.AsSpan(), out int byteCount) && byteCount == TokenByteCount;
}
