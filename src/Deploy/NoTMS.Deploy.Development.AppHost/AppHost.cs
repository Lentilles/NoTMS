using NoTMS.Deploy.Development.AppHost.Extensions;
using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var kafka = builder.AddKafka("NoTmsBroker");
var authRedis = builder.AddRedis("AuthRedis");

var authService = builder.AddServiceWithDb("Auth")
    .WithReference(authRedis)
    .WithReference(kafka);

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
    .WithApiReference(authService)
    .WithApiReference(commentsService)
    .WithApiReference(tenantsService)
    .WithApiReference(testDocService)
    .WithApiReference(usersService);

builder.Build().Run();