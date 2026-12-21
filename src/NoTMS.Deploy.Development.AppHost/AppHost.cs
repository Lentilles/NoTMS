using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var kafka = builder.AddKafka("NoTmsBroker");

var api = builder.AddDotnetProject("NoTMS",
    Path.Combine("..", "NoTMS.Auth.WebApi", "NoTMS.Auth.WebApi.csproj"))
    .WithReference(kafka);

builder.AddScalarApiReference(options => options
        .WithTheme(ScalarTheme.Halloween)
        .AllowSelfSignedCertificates())
    .WithApiReference(api);

builder.Build().Run();