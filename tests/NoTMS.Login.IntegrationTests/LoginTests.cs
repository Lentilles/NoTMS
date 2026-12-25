using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using FluentValidation;
using Grpc.Core;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NoTMS.Auth.Contracts.Grpc.V1;
using NoTMS.Auth.Infrastructure.Data;
using NoTMS.Auth.Validation.Login;
using NoTMS.Auth.WebApi;
using NoTMS.Gateway.Application.Auth;
using NoTMS.Gateway.WebApi;
using Xunit;
using AuthLoginCommand = NoTMS.Auth.Application.Login.LoginCommand;
using GatewayLoginCommand = NoTMS.Gateway.Application.Auth.Login.LoginCommand;

namespace NoTMS.Login.IntegrationTests;

public sealed class LoginTests : IAsyncLifetime
{
    private const string Password = "Only-for-tests-42!";
    private readonly string _email = $"{Guid.NewGuid():N}@example.org";
    private readonly SqliteConnection _sqlite = new("Data Source=:memory:");
    private readonly HttpClient _client = new();
    private readonly X509Certificate2 _certificate = CreateServerCertificate();
    private WebApplication _auth = null!;
    private WebApplication _gateway = null!;
    private string _userId = null!;
    private int _authCalls;
    private bool _delay;
    private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _cancelled = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task InitializeAsync()
    {
        var auth = CreateBuilder(HttpProtocols.Http2, _certificate);
        auth.Configuration["Sessions:AccessLifetime"] = "00:15:00";
        auth.Configuration["Sessions:RefreshLifetime"] = "14.00:00:00";
        string? postgres = Environment.GetEnvironmentVariable("NOTMS_TEST_POSTGRES");
        auth.Configuration["ConnectionStrings:AuthDb"] = postgres;
        auth.AddAuthApi();

        if (postgres is null)
        {
            await _sqlite.OpenAsync();
            auth.Services.RemoveAll<IDbContextOptionsConfiguration<AuthDbContext>>();
            auth.Services.AddDbContext<AuthDbContext>(options => options.UseSqlite(_sqlite));
        }

        _auth = auth.Build();
        _auth.Use(async (context, next) =>
        {
            Interlocked.Increment(ref _authCalls);
            if (_delay)
            {
                _started.TrySetResult();
                try
                {
                    await Task.Delay(Timeout.Infinite, context.RequestAborted);
                }
                catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
                {
                    _cancelled.TrySetResult();
                    throw;
                }
            }
            await next();
        });
        _auth.MapAuthApi();
        await using (var scope = _auth.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
            if (postgres is null)
            {
                await database.Database.EnsureCreatedAsync();
            }
            else
            {
                //TODO: Изолировать тесты в отдельной временной БД, чтобы миграции и тестовые пользователи не меняли общую базу.
                await database.Database.MigrateAsync();
            }

            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = new IdentityUser { Email = _email, UserName = _email };
            Assert.True((await users.CreateAsync(user, Password)).Succeeded);
            _userId = user.Id;
        }
        await _auth.StartAsync();

        var gateway = CreateGatewayBuilder();
        _gateway = GatewayApi.Build(gateway);
        _gateway.MapGet("/fallback-test", () => "protected");
        await _gateway.StartAsync();
        _client.BaseAddress = new Uri(_gateway.Urls.Single());
    }

    private WebApplicationBuilder CreateGatewayBuilder()
    {
        var gateway = CreateBuilder(HttpProtocols.Http1);
        gateway.Configuration["Auth:Address"] = "https://auth";
        gateway.Configuration["Auth:TrustedRootPem"] = _certificate.ExportCertificatePem();
        gateway.Configuration["Services:Auth:https:0"] = _auth.Urls.Single();
        gateway.Configuration["Auth:Timeout"] = "00:00:03";
        return gateway;
    }

    [Fact]
    public async Task LoginAndRegistrationLimitsRejectRequestsBeforeCallingAuth()
    {
        var builder = CreateGatewayBuilder();
        builder.Configuration["RateLimiting:LoginsPerMinute"] = "1";
        builder.Configuration["RateLimiting:RegistrationsPerMinute"] = "1";
        await using var app = GatewayApi.Build(builder);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        using var login = await client.PostAsJsonAsync("/v1/auth/login", new { email = _email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "192.0.2.1");
        using var secondLogin = await client.PostAsJsonAsync("/v1/auth/login",
            new { email = "other@example.org", password = Password });
        AssertLimited(secondLogin);
        Assert.Equal(1, Volatile.Read(ref _authCalls));

        var registration = new RegistrationRequest("Anna", "Ivanova", _email, Password);
        using var first = await client.PostAsJsonAsync("/v1/auth/register", registration);
        Assert.Equal(HttpStatusCode.Accepted, first.StatusCode);
        using var second = await client.PostAsJsonAsync("/v1/auth/register", registration);
        AssertLimited(second);
        Assert.Equal(2, Volatile.Read(ref _authCalls));
    }

    [Fact]
    public async Task GlobalLimitRejectsRequestsBeforeTokenValidation()
    {
        var session = await SignInAsync();
        var builder = CreateGatewayBuilder();
        builder.Configuration["RateLimiting:RequestsPerMinute"] = "1";
        await using var app = GatewayApi.Build(builder);
        app.MapGet("/fallback-test", () => "protected");
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        using var me = await client.GetAsync("/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        int before = Volatile.Read(ref _authCalls);

        using var blocked = await client.GetAsync("/fallback-test");
        AssertLimited(blocked);
        using var refresh = await client.PostAsJsonAsync("/v1/auth/refresh", new { session.RefreshToken });
        AssertLimited(refresh);
        Assert.Equal(before, Volatile.Read(ref _authCalls));
    }

    private static void AssertLimited(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.RetryAfter?.Delta > TimeSpan.Zero);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task EndpointWithoutAuthorizationMetadataRequiresAuthentication()
    {
        using var anonymous = await _client.GetAsync("/fallback-test");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var session = await SignInAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/fallback-test");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        using var authenticated = await _client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);
    }

    [Fact]
    public async Task DevelopmentProbesArePublicAndOpenApiDescribesAuthEndpoints()
    {
        var builder = CreateBuilder(HttpProtocols.Http1, environment: "Development");
        builder.Configuration["Auth:Address"] = "https://auth";
        builder.Configuration["Auth:Timeout"] = "00:00:03";
        await using var app = GatewayApi.Build(builder);
        app.MapGet("/fallback-test", () => "protected");
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        foreach (var path in new[] { "/health", "/alive" })
        {
            using var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var document = await client.GetFromJsonAsync<JsonObject>("/openapi/v1.json");
        var paths = document!["paths"]!.AsObject();
        Assert.NotNull(paths["/fallback-test"]!["get"]!["security"]![0]!["Bearer"]);
        Assert.Null(paths.Single(path => path.Key.EndsWith("/auth/login")).Value!["post"]!["security"]);

        foreach (var route in new[] { "login", "register", "me", "refresh", "logout" })
        {
            string method = route == "me" ? "get" : "post";
            var path = paths.Single(entry => entry.Key.EndsWith($"/auth/{route}")).Value;
            var responses = path![method]!["responses"]!;
            Assert.NotNull(responses["500"]!["content"]!["application/problem+json"]);
            Assert.NotNull(responses["502"]!["content"]!["application/problem+json"]);
            Assert.NotNull(responses["503"]!["content"]!["application/problem+json"]);
            Assert.NotNull(responses["504"]!["content"]!["application/problem+json"]);
            if (route == "refresh")
            {
                Assert.NotNull(responses["400"]!["content"]!["application/problem+json"]);
                Assert.Null(responses["401"]);
            }
            if (route != "me")
            {
                Assert.NotNull(responses["422"]!["content"]!["application/problem+json"]);
            }
        }
    }

    private sealed class StubAuthService : AuthService.AuthServiceBase
    {
        public Session Reply { get; set; } = new();

        public override Task<Session> Login(LoginRequest request, ServerCallContext context) => Task.FromResult(Reply);
        public override Task<Session> Refresh(RefreshRequest request, ServerCallContext context) => Task.FromResult(Reply);
        public override Task<ValidateTokenResponse> ValidateToken(ValidateTokenRequest request, ServerCallContext context)
            => Task.FromResult(new ValidateTokenResponse { UserId = "user" });
        public override Task<Google.Protobuf.WellKnownTypes.Empty> Logout(LogoutRequest request, ServerCallContext context)
            => throw new RpcException(new Status(StatusCode.Internal, "private Auth details"));
    }

    private WebApplication BuildStubServer(StubAuthService stub)
    {
        var auth = CreateBuilder(HttpProtocols.Http2, _certificate);
        auth.Services.AddGrpc();
        auth.Services.AddSingleton(stub);
        var server = auth.Build();
        server.MapGrpcService<StubAuthService>();
        return server;
    }

    private WebApplication BuildGatewayForStub(WebApplication server)
    {
        var gateway = CreateGatewayBuilder();
        gateway.Configuration["Services:Auth:https:0"] = server.Urls.Single();
        return GatewayApi.Build(gateway);
    }

    [Fact]
    public async Task UnexpectedAuthResponsesAndGatewayFailuresHaveDistinctStatusCodes()
    {
        await using var server = BuildStubServer(new StubAuthService());
        await server.StartAsync();
        await using var app = BuildGatewayForStub(server);
        app.MapGet("/gateway-error", () => Task.FromException(new InvalidOperationException("private Gateway details")))
            .AllowAnonymous();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        string token = new('A', 43);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var logout = await client.PostAsJsonAsync("/v1/auth/logout", new { refreshToken = token });
        using var me = await client.GetAsync("/v1/auth/me");
        using var local = await client.GetAsync("/gateway-error");
        await AssertProblemAsync(logout, HttpStatusCode.BadGateway);
        await AssertProblemAsync(me, HttpStatusCode.BadGateway);
        await AssertProblemAsync(local, HttpStatusCode.InternalServerError);

        static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
        {
            Assert.Equal(expected, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
            string body = await response.Content.ReadAsStringAsync();
            Assert.Equal((int)expected, JsonNode.Parse(body)!["status"]!.GetValue<int>());
            Assert.DoesNotContain("private", body);
        }
    }

    [Fact]
    public async Task LoginAndRefreshRejectInvalidTokenPairsWithoutExposingTokens()
    {
        var stub = new StubAuthService();
        await using var server = BuildStubServer(stub);
        await server.StartAsync();
        await using var app = BuildGatewayForStub(server);
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        string token = new('A', 43);
        string malformed = new('!', 43);
        foreach (var reply in new[]
        {
            new Session(),
            new Session { AccessToken = token },
            new Session { RefreshToken = token },
            new Session { AccessToken = malformed, RefreshToken = token },
            new Session { AccessToken = token, RefreshToken = malformed },
            new Session { AccessToken = token, RefreshToken = token }
        })
        {
            stub.Reply = reply;
            using var login = await client.PostAsJsonAsync("/v1/auth/login", new { email = _email, password = Password });
            using var refresh = await client.PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = token });
            foreach (var response in new[] { login, refresh })
            {
                Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
                Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
                string body = await response.Content.ReadAsStringAsync();
                Assert.DoesNotContain(token, body);
                Assert.DoesNotContain(malformed, body);
            }
        }
    }

    private static X509Certificate2 CreateServerCertificate()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=localhost", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        names.AddDnsName("localhost");
        request.CertificateExtensions.Add(names.Build());
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddHours(1));
    }

    private static WebApplicationBuilder CreateBuilder(HttpProtocols protocols, X509Certificate2? certificate = null,
        string environment = "Testing")
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.Logging.SetMinimumLevel(LogLevel.Error);
        builder.WebHost.ConfigureKestrel(server =>
            server.Listen(IPAddress.Loopback, 0, endpoint =>
            {
                endpoint.Protocols = protocols;
                if (certificate is not null)
                {
                    endpoint.UseHttps(certificate);
                }
            }));
        return builder;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password, CancellationToken token = default)
        => _client.PostAsJsonAsync("/v1/auth/login", new { email, password }, token);

    private async Task<AuthSession> SignInAsync()
    {
        using var response = await LoginAsync(_email.ToUpperInvariant(), Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        return Assert.IsType<AuthSession>(await response.Content.ReadFromJsonAsync<AuthSession>());
    }

    private async Task<HttpResponseMessage> MeAsync(string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/v1/auth/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-User-Id", "untrusted");
        return await _client.SendAsync(request);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    [Fact]
    public async Task RegistrationStoresNamesWithoutIssuingASession()
    {
        string email = $"{Guid.NewGuid():N}@example.org";
        var request = new RegistrationRequest(" Анна ", " Иванова ", email, Password);
        using var response = await _client.PostAsJsonAsync("/v1/auth/register", request);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());

        await using var scope = _auth.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = Assert.IsType<IdentityUser>(await users.FindByEmailAsync(email));
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        Assert.False(await db.RefreshSessions.AnyAsync(session => session.UserId == user.Id));
        var claims = await users.GetClaimsAsync(user);
        Assert.Contains(claims, claim => claim.Type == ClaimTypes.GivenName && claim.Value == "Анна");
        Assert.Contains(claims, claim => claim.Type == ClaimTypes.Surname && claim.Value == "Иванова");

        using var login = await LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task DuplicateRegistrationDoesNotIssueAnotherSession()
    {
        var request = new RegistrationRequest("Anna", "Ivanova", _email.ToUpperInvariant(), Password + "1");
        using var response = await _client.PostAsJsonAsync("/v1/auth/register", request);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        await using var scope = _auth.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        Assert.False(await db.RefreshSessions.AnyAsync(session => session.UserId == _userId));

        using var login = await LoginAsync(_email, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task RegistrationRejectsEmailWithNullCharacterBeforeCallingAuth()
    {
        var request = new RegistrationRequest("Anna", "Ivanova", "anna@exam\0ple.org", Password);
        using var response = await _client.PostAsJsonAsync("/v1/auth/register", request);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _authCalls));
    }

    [Theory]
    [InlineData("An\0na", "Ivanova")]
    [InlineData("Anna", "Ivan\0ova")]
    public async Task RegistrationRejectsNullCharacterInNames(string firstName, string lastName)
    {
        foreach (string email in new[] { _email, $"{Guid.NewGuid():N}@example.org" })
        {
            var request = new RegistrationRequest(firstName, lastName, email, Password);
            using var response = await _client.PostAsJsonAsync("/v1/auth/register", request);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        }

        Assert.Equal(0, Volatile.Read(ref _authCalls));

        await using var scope = _gateway.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<AuthService.AuthServiceClient>();
        using var call = client.RegisterAsync(new RegisterRequest
        {
            FirstName = firstName, LastName = lastName, Email = _email, Password = Password
        }, deadline: DateTime.UtcNow.AddSeconds(5));
        var error = await Assert.ThrowsAsync<RpcException>(() => call.ResponseAsync);
        Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);
    }

    [Fact]
    public async Task InvalidRegistrationLeavesEmailAvailable()
    {
        string email = $"{Guid.NewGuid():N}@example.org";
        var request = new RegistrationRequest("Anna", "Ivanova", email, Password);
        foreach (var invalid in new[]
        {
            request with { FirstName = " " }, request with { LastName = new string('a', 101) },
            request with { Email = "invalid" }, request with { Password = "weak" }
        })
        {
            using var response = await _client.PostAsJsonAsync("/v1/auth/register", invalid);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        }

        await using var scope = _gateway.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<AuthService.AuthServiceClient>();
        using var call = client.RegisterAsync(new RegisterRequest
        {
            FirstName = "Anna", Email = email, Password = Password
        }, deadline: DateTime.UtcNow.AddSeconds(5));
        var error = await Assert.ThrowsAsync<RpcException>(() => call.ResponseAsync);
        Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);

        using var valid = await _client.PostAsJsonAsync("/v1/auth/register", request);
        Assert.Equal(HttpStatusCode.Accepted, valid.StatusCode);
        using var login = await LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task OpaqueTokensAuthenticateOnlyThroughAuthAndAreStoredAsHashes()
    {
        var session = await SignInAsync();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", session.AccessToken);
        Assert.NotEqual(session.AccessToken, session.RefreshToken);
        Assert.DoesNotContain(session.RefreshToken, session.ToString());

        await using var scope = _auth.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var saved = await db.RefreshSessions.SingleAsync(row => row.UserId == _userId);
        Assert.Equal(Hash(session.RefreshToken), saved.TokenHash);
        Assert.Equal(Hash(session.AccessToken), saved.AccessTokenHash);
        Assert.InRange(saved.ExpiresAt, DateTimeOffset.UtcNow.AddDays(13), DateTimeOffset.UtcNow.AddDays(15));
        Assert.NotEqual(Guid.Empty, saved.SessionId);
        Assert.NotNull(saved.AccessExpiresAt);
        Assert.InRange(saved.AccessExpiresAt.Value, DateTimeOffset.UtcNow.AddMinutes(14), DateTimeOffset.UtcNow.AddMinutes(16));

        using var me = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var user = await me.Content.ReadFromJsonAsync<AuthenticatedUser>();
        Assert.Equal(_userId, user!.UserId);
        Assert.Equal(saved.SessionId.ToString("N"), user.SessionId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExpiredOrMissingAccessExpiryStillAllowsRefresh(bool legacySession)
    {
        var session = await SignInAsync();
        await using var scope = _auth.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        DateTimeOffset? expiry = legacySession ? null : DateTimeOffset.UtcNow.AddMinutes(-1);
        await db.RefreshSessions.Where(row => row.UserId == _userId)
            .ExecuteUpdateAsync(update => update.SetProperty(row => row.AccessExpiresAt, expiry));
        using var expired = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);

        using var response = await _client.PostAsJsonAsync("/v1/auth/refresh", new { session.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renewed = Assert.IsType<AuthSession>(await response.Content.ReadFromJsonAsync<AuthSession>());
        using var current = await MeAsync(renewed.AccessToken);
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
    }

    private static string[] MalformedTokens()
    {
        string prefix = new('A', 42);
        return
        [
            prefix, prefix + "AA", prefix + "A=", prefix + "=", prefix + "B",
            "+" + prefix, "/" + prefix, prefix.Insert(10, " "), prefix.Insert(10, ".")
        ];
    }

    [Theory]
    [InlineData("refresh", HttpStatusCode.BadRequest)]
    [InlineData("logout", HttpStatusCode.NoContent)]
    public async Task MalformedRefreshTokensAreRejectedBeforeCallingAuth(string action, HttpStatusCode unknownStatus)
    {
        string path = $"/v1/auth/{action}";
        string?[] malformed = [null, "", " ", .. MalformedTokens()];
        foreach (var refreshToken in malformed)
        {
            using var response = await _client.PostAsJsonAsync(path, new { refreshToken });
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            Assert.Equal(0, Volatile.Read(ref _authCalls));
        }

        using var unknown = await _client.PostAsJsonAsync(path, new { refreshToken = "-_" + new string('A', 41) });
        Assert.Equal(unknownStatus, unknown.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _authCalls));
    }

    [Fact]
    public async Task MalformedBearerTokensAreRejectedBeforeCallingAuth()
    {
        foreach (var token in MalformedTokens())
        {
            using var response = await MeAsync(token);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
            Assert.Equal(0, Volatile.Read(ref _authCalls));
        }

        using var unknown = await MeAsync("-_" + new string('A', 41));
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _authCalls));
    }

    [Fact]
    public async Task MissingInvalidAndRefreshTokensCannotAuthenticate()
    {
        using var missing = await _client.GetAsync("/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, missing.StatusCode);
        Assert.Equal("Bearer", Assert.Single(missing.Headers.WwwAuthenticate).Scheme);
        using var invalid = await MeAsync(new string('a', 43));
        Assert.Equal(HttpStatusCode.Unauthorized, invalid.StatusCode);
        var session = await SignInAsync();
        using var refresh = await MeAsync(session.RefreshToken);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    private async Task<AuthSession> RotateAsync(AuthSession previous)
    {
        using var response = await _client.PostAsJsonAsync("/v1/auth/refresh", new { previous.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var pair = Assert.IsType<AuthSession>(await response.Content.ReadFromJsonAsync<AuthSession>());
        Assert.NotEqual(previous.RefreshToken, pair.RefreshToken);
        using var old = await MeAsync(previous.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, old.StatusCode);
        using var current = await MeAsync(pair.AccessToken);
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);
        return pair;
    }

    private async Task AssertRevokedAsync(AuthSession pair)
    {
        using var revoked = await MeAsync(pair.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        using var refresh = await _client.PostAsJsonAsync("/v1/auth/refresh", new { pair.RefreshToken });
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);
        Assert.Empty(refresh.Headers.WwwAuthenticate);
    }

    [Theory]
    [InlineData("refresh", HttpStatusCode.BadRequest)]
    [InlineData("logout", HttpStatusCode.NoContent)]
    public async Task OldTokenRevokesOnlyItsSessionAcrossRotations(string action, HttpStatusCode expected)
    {
        var first = await SignInAsync();
        var other = await SignInAsync();
        var second = await RotateAsync(first);
        var current = await RotateAsync(second);
        await using var scope = _auth.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var id = await db.RefreshSessions.Where(s => s.TokenHash == Hash(current.RefreshToken))
            .Select(s => s.SessionId).SingleAsync();
        var history = db.UsedRefreshTokens.Where(t => t.SessionId == id);
        Assert.Equal(2, await history.CountAsync());
        Assert.True(await history.AnyAsync(t => t.TokenHash == Hash(first.RefreshToken)));

        using var response = await _client.PostAsJsonAsync($"/v1/auth/{action}", new { first.RefreshToken });
        Assert.Equal(expected, response.StatusCode);
        Assert.False(await history.AnyAsync());
        await AssertRevokedAsync(current);
        using var unaffected = await MeAsync(other.AccessToken);
        Assert.Equal(HttpStatusCode.OK, unaffected.StatusCode);
    }

    [Fact]
    public async Task UnknownRefreshDoesNotRevokeSessionAndCurrentTokenCanLogOut()
    {
        var first = await SignInAsync();
        using var unknown = await _client.PostAsJsonAsync("/v1/auth/refresh", new { refreshToken = new string('A', 43) });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Empty(unknown.Headers.WwwAuthenticate);
        Assert.True(unknown.Headers.CacheControl?.NoStore);
        Assert.Equal("application/problem+json", unknown.Content.Headers.ContentType?.MediaType);
        var problem = await unknown.Content.ReadFromJsonAsync<JsonObject>();
        Assert.Equal(400, problem!["status"]!.GetValue<int>());
        var current = await RotateAsync(first);
        using var logout = await _client.PostAsJsonAsync("/v1/auth/logout", new { current.RefreshToken });
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        await AssertRevokedAsync(current);
    }

    [PostgresFact]
    public Task ConcurrentRefreshRevokesWinningPair() => RaceRotationAsync("refresh", HttpStatusCode.BadRequest);

    [PostgresFact]
    public Task ConcurrentLogoutRevokesWinningPair() => RaceRotationAsync("logout", HttpStatusCode.NoContent);

    private async Task RaceRotationAsync(string action, HttpStatusCode expected)
    {
        var first = await SignInAsync();
        await using var scope = _auth.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""
            SELECT 1 FROM "RefreshSessions" WHERE "TokenHash" = {Hash(first.RefreshToken)} FOR UPDATE
            """);

        // Queue both writes behind the row lock in a known order on separate connections.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        async Task WaitForWritersAsync(int count)
        {
            while (await db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_locks
                WHERE NOT granted AND pid IN (
                    SELECT pid FROM pg_locks WHERE relation = '"RefreshSessions"'::regclass
                    AND mode = 'RowExclusiveLock' AND granted)
                """).SingleAsync(timeout.Token) < count)
            {
                await Task.Delay(10, timeout.Token);
            }
        }

        var winner = _client.PostAsJsonAsync("/v1/auth/refresh", new { first.RefreshToken });
        await WaitForWritersAsync(1);
        var concurrent = _client.PostAsJsonAsync($"/v1/auth/{action}", new { first.RefreshToken });
        await WaitForWritersAsync(2);
        await transaction.CommitAsync();
        using var rotated = await winner;
        using var response = await concurrent;
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        Assert.Equal(expected, response.StatusCode);
        await AssertRevokedAsync(Assert.IsType<AuthSession>(await rotated.Content.ReadFromJsonAsync<AuthSession>()));
    }

    [Fact]
    public async Task RoleChangesAndLockoutAreEffectiveOnNextRequest()
    {
        var session = await SignInAsync();
        await using var scope = _auth.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        string role = $"reader-{_userId}";
        Assert.True((await roles.CreateAsync(new IdentityRole(role))).Succeeded);
        var user = (await users.FindByIdAsync(_userId))!;
        Assert.True((await users.AddToRoleAsync(user, role)).Succeeded);
        using var updated = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Contains(role, (await updated.Content.ReadFromJsonAsync<AuthenticatedUser>())!.Roles);

        Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(1))).Succeeded);
        using var locked = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        using var refresh = await _client.PostAsJsonAsync("/v1/auth/refresh", new { session.RefreshToken });
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);
    }

    [Fact]
    public async Task ChangedSecurityStampRejectsBothTokens()
    {
        var session = await SignInAsync();
        await using var scope = _auth.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = (await users.FindByIdAsync(_userId))!;
        Assert.True((await users.UpdateSecurityStampAsync(user)).Succeeded);

        using var rejected = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
        using var refresh = await _client.PostAsJsonAsync("/v1/auth/refresh", new { session.RefreshToken });
        Assert.Equal(HttpStatusCode.BadRequest, refresh.StatusCode);
    }

    [Fact]
    public async Task AuthOutageCannotReuseAPreviouslyAuthenticatedToken()
    {
        var session = await SignInAsync();
        using var ok = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        await _auth.StopAsync();
        using var failed = await MeAsync(session.AccessToken);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
    }

    private static async Task<JsonObject> ReadLoginProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var challenge = Assert.Single(response.Headers.WwwAuthenticate);
        Assert.Equal("NoTMS-Login", challenge.Scheme);
        Assert.Equal("realm=\"NoTMS\"", challenge.Parameter);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = Assert.IsType<JsonObject>(await response.Content.ReadFromJsonAsync<JsonObject>());
        Assert.Equal(401, problem["status"]!.GetValue<int>());
        problem.Remove("traceId");
        return problem;
    }

    [Fact]
    public async Task WrongPasswordUnknownUserAndLockoutReturnSameErrorWithoutSessions()
    {
        using var unknown = await LoginAsync("missing@example.org", Password);
        var expected = await ReadLoginProblemAsync(unknown);
        for (int attempt = 0; attempt < 5; attempt++)
        {
            using var wrong = await LoginAsync(_email, "incorrect");
            Assert.True(JsonNode.DeepEquals(expected, await ReadLoginProblemAsync(wrong)));
        }

        using var locked = await LoginAsync(_email, Password);
        Assert.True(JsonNode.DeepEquals(expected, await ReadLoginProblemAsync(locked)));
        await using var scope = _auth.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AuthDbContext>();
        Assert.False(await db.RefreshSessions.AnyAsync(row => row.UserId == _userId));
    }

    [Fact]
    public async Task PasswordAloneCannotLogInWhenSecondFactorIsEnabled()
    {
        await using var scope = _auth.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByIdAsync(_userId);
        Assert.True((await users.SetTwoFactorEnabledAsync(user!, true)).Succeeded);
        using var response = await LoginAsync(_email, Password);
        await ReadLoginProblemAsync(response);
    }

    [Fact]
    public async Task BothServicesRegisterOneSharedValidatorAndAcceptMaximumFieldLengths()
    {
        await using var auth = _auth.Services.CreateAsyncScope();
        await using var gateway = _gateway.Services.CreateAsyncScope();
        var authValidator = Assert.Single(auth.ServiceProvider.GetServices<IValidator<AuthLoginCommand>>());
        var gatewayValidator = Assert.Single(gateway.ServiceProvider.GetServices<IValidator<GatewayLoginCommand>>());
        Assert.IsType<LoginValidator<AuthLoginCommand>>(authValidator);
        Assert.IsType<LoginValidator<GatewayLoginCommand>>(gatewayValidator);

        string email = new string('a', 244) + "@example.org";
        string password = new string('x', 1024);
        Assert.True((await authValidator.ValidateAsync(new AuthLoginCommand(email, password))).IsValid);
        Assert.True((await gatewayValidator.ValidateAsync(new GatewayLoginCommand(email, password))).IsValid);
    }

    private LoginRequest[] InvalidLoginRequests() =>
        [
            new() { Email = "", Password = Password },
            new() { Email = "invalid-email", Password = Password },
            new() { Email = "an\0na@example.org", Password = Password },
            new() { Email = new string('a', 245) + "@example.org", Password = Password },
            new() { Email = _email, Password = "" },
            new() { Email = _email, Password = "   " },
            new() { Email = _email, Password = new string('x', 1025) }
        ];

    [Fact]
    public async Task AuthValidatesDirectGrpcLoginBeforeCheckingCredentials()
    {
        await using var scope = _gateway.Services.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<AuthService.AuthServiceClient>();
        foreach (var request in InvalidLoginRequests())
        {
            using var call = client.LoginAsync(request, deadline: DateTime.UtcNow.AddSeconds(5));
            var error = await Assert.ThrowsAsync<RpcException>(() => call.ResponseAsync);
            Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);
        }

        await using var authScope = _auth.Services.CreateAsyncScope();
        var db = authScope.ServiceProvider.GetRequiredService<AuthDbContext>();
        var user = await db.Users.SingleAsync(user => user.Id == _userId);
        Assert.Equal(0, user.AccessFailedCount);
        Assert.False(await db.RefreshSessions.AnyAsync(row => row.UserId == _userId));
    }

    [Fact]
    public async Task InvalidInputFailsLocallyAndUnreachableAuthReturnsServiceUnavailable()
    {
        await _auth.StopAsync();
        foreach (var request in InvalidLoginRequests())
        {
            using var invalid = await LoginAsync(request.Email, request.Password);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, invalid.StatusCode);
            Assert.Empty(invalid.Headers.WwwAuthenticate);
        }

        using var unavailable = await LoginAsync(_email, Password);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
    }

    [Fact]
    public async Task GrpcDeadlineReturnsGatewayTimeout()
    {
        _delay = true;
        using var response = await LoginAsync(_email, Password);
        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    }

    [Fact]
    public async Task ClientCancellationAbortsGrpcCall()
    {
        _delay = true;
        using var cancellation = new CancellationTokenSource();
        var pending = LoginAsync(_email, Password, cancellation.Token);
        await _started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        await _cancelled.Task.WaitAsync(TimeSpan.FromSeconds(2));
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        if (_gateway is not null)
        {
            await _gateway.DisposeAsync();
        }

        if (_auth is not null)
        {
            await _auth.DisposeAsync();
        }

        await _sqlite.DisposeAsync();
        _certificate.Dispose();
    }
}
