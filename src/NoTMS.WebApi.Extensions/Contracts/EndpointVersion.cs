using Asp.Versioning;

namespace NoTMS.WebApi.Extensions.Contracts;

public class EndpointVersion
{
    public int Number { get; }
    
    public string OpenApiDocumentName => $"v{Number}";
    
    public ApiVersion ApiVersion { get; }
    
    private EndpointVersion(int number)
    {
        Number = number;
        ApiVersion = new ApiVersion(number);
    }
    
    public static EndpointVersion V1 { get; } = new(1);
    public static EndpointVersion V2 { get; } = new(2);
}
