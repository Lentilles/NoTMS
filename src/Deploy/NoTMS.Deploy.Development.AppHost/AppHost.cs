using NoTMS.Deploy.Development.AppHost.Path;
using Scalar.Aspire;

var builder = DistributedApplication.CreateBuilder(args);

var kafka = builder.AddKafka("NoTmsBroker");

var authService = builder.AddDotnetProject("NoTMSAuth",
        PathHelper.GetNoTMSServiceProjectPath("Auth"))
    .WithReference(kafka);

var commentsService = builder.AddDotnetProject("NoTMSComments",
        PathHelper.GetNoTMSServiceProjectPath("Comments"))
    .WithReference(kafka);

var tenantsService = builder.AddDotnetProject("NoTMSComments",
        PathHelper.GetNoTMSServiceProjectPath("Tenants"))
    .WithReference(kafka);

var testDocService = builder.AddDotnetProject("NoTMSComments",
        PathHelper.GetNoTMSServiceProjectPath("TestDoc"))
    .WithReference(kafka);

var usersService = builder.AddDotnetProject("NoTMSComments",
        PathHelper.GetNoTMSServiceProjectPath("Users"))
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