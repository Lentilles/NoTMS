using NoTMS.Deploy.Development.AppHost.Extensions;
using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var kafka = builder.AddKafka("NoTmsBroker");

var authService = builder.AddServiceWithDb("Auth", waitForDatabase: true)
    .WithReference(kafka);

var apiGatewayService = builder.AddService("Gateway")
    .WithReference(authService)
    .WaitFor(authService);

var commentsService = builder.AddServiceWithDb("Comments")
    .WithReference(kafka);

var tenantsService = builder.AddServiceWithDb("Tenants")
    .WithReference(kafka);

var testDocService = builder.AddServiceWithDb("TestDoc")
    .WithReference(kafka);

var usersService = builder.AddServiceWithDb("Users")
    .WithReference(kafka);

builder.AddScalarApiReference(options => options
        .WithTheme(ScalarTheme.Halloween)
        .AllowSelfSignedCertificates())
    .WithApiReference(apiGatewayService);

builder.Build().Run();
