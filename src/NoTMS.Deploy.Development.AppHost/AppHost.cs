using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("NoTMS",
    Path.Combine("..", "NoTMS.Common.WebApi", "NoTMS.Common.WebApi.csproj"));

builder.AddScalarApiReference(options => options
        .WithTheme(ScalarTheme.Halloween)
        .AllowSelfSignedCertificates())
    .WithApiReference(api);

builder.Build().Run();