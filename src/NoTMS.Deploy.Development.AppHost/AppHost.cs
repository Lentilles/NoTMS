using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("NoTMS", 
        Path.Combine("..", "NoTMS.Common.WebApi", "NoTMS.Common.WebApi.csproj"));

builder.AddScalarApiReference(options =>
{
    options.Theme = ScalarTheme.Halloween;
    options.AllowSelfSignedCertificates = true;
})
.WithApiReference(api)
.WithUrlForEndpoint("https", x =>
{
    x.Url = "/scalar";
    x.DisplayText = "Scalar Doc";
});

builder.Build().Run();
