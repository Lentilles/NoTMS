using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("NoTMS",
    Path.Combine("..", "NoTMS.Runtimes.WebApi", "NoTMS.Runtimes.WebApi.csproj"));

builder.AddKafka("NoTmsBroker");

builder.AddScalarApiReference(options => options
        .WithTheme(ScalarTheme.Halloween)
        .AllowSelfSignedCertificates())
    .WithApiReference(api);

builder.Build().Run();