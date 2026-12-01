using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Xaquiamuni.Api.Autenticacao;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Tests.Integration;

[Trait("Category", "SqlServerIntegration")]
public sealed class GoogleCustomerSqlServerIntegrationTests
{
    private const string Password = "Synthetic password 57!";

    [SqlServerIntegrationFact]
    public async Task ExplicitLink_RejectsUnauthorizedRequestsAndSignsInBySubjectOnly()
    {
        await using var db = await SqlServerTestDatabase.CreateAsync(semPix: true);
        using var google = new GoogleOidcTestProvider();
        using var remote = new HttpClient(google, disposeHandler: false);
        using var factory = CreateFactory(db, google);
        var id = await CreateUser(factory, "synthetic@example.invalid");
        using var anonymous = Browser(factory);
        using var noSession = await Link(anonymous);
        Assert.Equal(HttpStatusCode.Unauthorized, noSession.StatusCode);
        var unlinked = await Authorize(remote, await Post(anonymous, GoogleAuthentication.Start));
        using var unlinkedResponse = await anonymous.GetAsync(unlinked.PathAndQuery);
        Assert.Equal(HttpStatusCode.Unauthorized, unlinkedResponse.StatusCode);

        using var browser = Browser(factory);
        await LocalLogin(browser, "synthetic@example.invalid");
        using var missing = await Link(browser, "");
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        using var wrong = await Link(browser, "Incorrect synthetic password!");
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);

        google.EmailVerified = false;
        var unverified = await Authorize(remote, await Link(browser), expectAccountSelection: true);
        using var unverifiedResult = await browser.GetAsync(unverified.PathAndQuery);
        Assert.Equal(HttpStatusCode.BadRequest, unverifiedResult.StatusCode);
        google.EmailVerified = true;
        google.Email = null;
        var noEmail = await Authorize(remote, await Link(browser));
        using var noEmailResult = await browser.GetAsync(noEmail.PathAndQuery);
        Assert.Equal(HttpStatusCode.BadRequest, noEmailResult.StatusCode);
        google.Email = "different@example.invalid";

        var callback = await Authorize(remote, await Link(browser));
        using var linked = await browser.GetAsync(callback.PathAndQuery);
        Assert.Equal(HttpStatusCode.NoContent, linked.StatusCode);
        using var replay = await browser.GetAsync(callback.PathAndQuery);
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        var repeat = await Authorize(remote, await Link(browser));
        using var repeated = await browser.GetAsync(repeat.PathAndQuery);
        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        google.Subject = "replacement";
        var replace = await Authorize(remote, await Link(browser));
        using var replaced = await browser.GetAsync(replace.PathAndQuery);
        Assert.Equal(HttpStatusCode.Conflict, replaced.StatusCode);

        google.Subject = "synthetic-subject";
        foreach (var email in new[] { "new@example.invalid", null })
        {
            google.Email = email;
            using var fresh = Browser(factory);
            var login = await Authorize(remote, await Post(fresh, GoogleAuthentication.Start + "?returnUrl=/checkout"));
            using var signedIn = await fresh.GetAsync(login.PathAndQuery);
            Assert.Equal(HttpStatusCode.Redirect, signedIn.StatusCode);
            Assert.Equal("/checkout", signedIn.Headers.Location!.OriginalString);
            using var me = await fresh.GetAsync(AuthEndpoints.MeEndpoint);
            Assert.Equal(HttpStatusCode.OK, me.StatusCode);
            using var admin = await fresh.GetAsync(AdminAuthEndpoints.MeEndpoint);
            Assert.Equal(HttpStatusCode.Forbidden, admin.StatusCode);
            using var logout = await Post(fresh, AuthEndpoints.LogoutEndpoint);
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
            using var signedOut = await fresh.GetAsync(AuthEndpoints.MeEndpoint);
            Assert.Equal(HttpStatusCode.Unauthorized, signedOut.StatusCode);
        }
        google.Subject = "SYNTHETIC-SUBJECT";
        using var casing = Browser(factory);
        var casingProof = await Authorize(remote, await Post(casing, GoogleAuthentication.Start));
        using var casingRejected = await casing.GetAsync(casingProof.PathAndQuery);
        Assert.Equal(HttpStatusCode.Unauthorized, casingRejected.StatusCode);
        google.Subject = "synthetic-subject";

        using var beforeRoleChange = Browser(factory);
        var lastLogin = await Authorize(remote, await Post(beforeRoleChange, GoogleAuthentication.Start));
        using var beforeChange = await beforeRoleChange.GetAsync(lastLogin.PathAndQuery);
        Assert.Equal(HttpStatusCode.Redirect, beforeChange.StatusCode);
        await using (var roleScope = factory.Services.CreateAsyncScope())
        {
            var roles = roleScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
            Assert.True((await roles.CreateAsync(new IdentityRole<Guid>(XaquiamuniRoles.Administrador))).Succeeded);
            var manager = roleScope.ServiceProvider.GetRequiredService<UserManager<XaquiamuniUser>>();
            Assert.True((await manager.AddToRoleAsync((await manager.FindByIdAsync(id.ToString()))!,
                XaquiamuniRoles.Administrador)).Succeeded);
        }
        using var elevated = await beforeRoleChange.GetAsync(AdminAuthEndpoints.MeEndpoint);
        Assert.Equal(HttpStatusCode.Unauthorized, elevated.StatusCode);

        await using var context = db.CreateVerificationContext();
        Assert.Equal("synthetic@example.invalid", (await context.Users.SingleAsync()).Email);
        var loginRow = Assert.Single(await context.UserLogins.ToListAsync());
        Assert.Equal(id, loginRow.UserId);
        Assert.Equal("synthetic-subject", loginRow.ProviderKey);
        Assert.Empty(await context.UserTokens.ToListAsync());
    }

    [SqlServerIntegrationFact]
    public async Task ChangedSessionOrStampAndExpiredProofCannotLink()
    {
        await using var db = await SqlServerTestDatabase.CreateAsync(semPix: true);
        using var google = new GoogleOidcTestProvider();
        using var remote = new HttpClient(google, disposeHandler: false);
        var clock = new TestClock();
        using var factory = CreateFactory(db, google, clock: clock);
        var id = await CreateUser(factory, "client@example.invalid");
        using var browser = Browser(factory);
        await LocalLogin(browser, "client@example.invalid");
        var oldSession = await Authorize(remote, await Link(browser));
        await LocalLogin(browser, "client@example.invalid");
        using var switched = await browser.GetAsync(oldSession.PathAndQuery);
        Assert.Equal(HttpStatusCode.Unauthorized, switched.StatusCode);

        var oldStamp = await Authorize(remote, await Link(browser));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<XaquiamuniUser>>();
            Assert.True((await manager.UpdateSecurityStampAsync((await manager.FindByIdAsync(id.ToString()))!)).Succeeded);
        }
        using var stamped = await browser.GetAsync(oldStamp.PathAndQuery);
        Assert.Equal(HttpStatusCode.Unauthorized, stamped.StatusCode);
        await LocalLogin(browser, "client@example.invalid");
        var expiring = await Authorize(remote, await Link(browser));
        clock.Offset = TimeSpan.FromMinutes(6);
        using var expired = await browser.GetAsync(expiring.PathAndQuery);
        Assert.Equal(HttpStatusCode.Unauthorized, expired.StatusCode);
        await using var context = db.CreateVerificationContext();
        Assert.Empty(await context.UserLogins.ToListAsync());
    }

    [SqlServerIntegrationFact]
    public async Task ConcurrentCallbacksForSameSubjectHaveExactlyOneWinner()
    {
        await using var db = await SqlServerTestDatabase.CreateAsync(semPix: true);
        using var google = new GoogleOidcTestProvider();
        using var remote = new HttpClient(google, disposeHandler: false);
        using var factory = CreateFactory(db, google);
        await CreateUser(factory, "one@example.invalid");
        await CreateUser(factory, "two@example.invalid");
        using var first = Browser(factory);
        using var second = Browser(factory);
        await LocalLogin(first, "one@example.invalid");
        await LocalLogin(second, "two@example.invalid");
        var callback1 = await Authorize(remote, await Link(first));
        var callback2 = await Authorize(remote, await Link(second));
        var responses = await Task.WhenAll(first.GetAsync(callback1.PathAndQuery), second.GetAsync(callback2.PathAndQuery));
        using var result1 = responses[0];
        using var result2 = responses[1];
        Assert.Equal(new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict },
            responses.Select(response => response.StatusCode).Order().ToArray());
        await using var context = db.CreateVerificationContext();
        Assert.Single(await context.UserLogins.ToListAsync());
        Assert.Empty(await context.UserTokens.ToListAsync());
    }

    [SqlServerIntegrationFact]
    public async Task FailedInsertRollsBackProofConsumptionAndFreshAuthorizationCanRetry()
    {
        await using var db = await SqlServerTestDatabase.CreateAsync(semPix: true);
        using var google = new GoogleOidcTestProvider();
        using var remote = new HttpClient(google, disposeHandler: false);
        using var factory = CreateFactory(db, google);
        await CreateUser(factory, "rollback@example.invalid");
        using var browser = Browser(factory);
        await LocalLogin(browser, "rollback@example.invalid");
        var callback = await Authorize(remote, await Link(browser));
        await using var context = db.CreateVerificationContext();
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TRIGGER dbo.GoogleLinkTestFailure ON dbo.AspNetUserLogins
            AFTER INSERT AS THROW 51017, 'Synthetic link insert failure', 1;
            """);
        using var failed = await browser.GetAsync(callback.PathAndQuery);
        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.Empty(await context.UserLogins.ToListAsync());
        Assert.Single(await context.UserTokens.ToListAsync());

        await context.Database.ExecuteSqlRawAsync("DROP TRIGGER dbo.GoogleLinkTestFailure;");
        var freshCallback = await Authorize(remote, await Link(browser));
        using var completed = await browser.GetAsync(freshCallback.PathAndQuery);
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
        Assert.Single(await context.UserLogins.ToListAsync());
        Assert.Empty(await context.UserTokens.ToListAsync());
    }

    [SqlServerIntegrationFact]
    public async Task TwoValidOidcCodesCannotConsumeTheSameLinkAuthorization()
    {
        await using var db = await SqlServerTestDatabase.CreateAsync(semPix: true);
        using var google = new GoogleOidcTestProvider();
        using var remote = new HttpClient(google, disposeHandler: false);
        using var factory = CreateFactory(db, google);
        await CreateUser(factory, "same-attempt@example.invalid");
        using var browser = Browser(factory);
        await LocalLogin(browser, "same-attempt@example.invalid");
        using var challenge = await Link(browser);
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        using var first = await remote.GetAsync(challenge.Headers.Location);
        using var second = await remote.GetAsync(challenge.Headers.Location);
        var arrived = 0;
        var bothRedeemed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        google.BeforeTokenResponse = ct =>
        {
            if (Interlocked.Increment(ref arrived) == 2)
                bothRedeemed.SetResult();
            return bothRedeemed.Task.WaitAsync(ct);
        };
        var results = await Task.WhenAll(browser.GetAsync(first.Headers.Location!.PathAndQuery),
            browser.GetAsync(second.Headers.Location!.PathAndQuery));
        using var result1 = results[0];
        using var result2 = results[1];
        Assert.Equal(new[] { HttpStatusCode.NoContent, HttpStatusCode.Unauthorized },
            results.Select(response => response.StatusCode).Order().ToArray());
        Assert.Equal(2, arrived);
        await using var context = db.CreateVerificationContext();
        Assert.Single(await context.UserLogins.ToListAsync());
        Assert.Empty(await context.UserTokens.ToListAsync());
    }

    [SqlServerIntegrationFact]
    public async Task IndependentControlsAndLocalEligibilityAudit()
    {
        await using var db = await SqlServerTestDatabase.CreateAsync(semPix: true);
        using var google = new GoogleOidcTestProvider();
        using var remote = new HttpClient(google, disposeHandler: false);
        using var loginOnly = CreateFactory(db, google, linking: false);
        using var browser = Browser(loginOnly);
        using var disabledLink = await Link(browser);
        Assert.Equal(HttpStatusCode.NotFound, disabledLink.StatusCode);

        using var linkOnly = CreateFactory(db, google, linkedLogin: false);
        using var linkBrowser = Browser(linkOnly);
        using var disabledLogin = await Post(linkBrowser, GoogleAuthentication.Start);
        Assert.Equal(HttpStatusCode.NotFound, disabledLogin.StatusCode);

        foreach (var state in new[] { "admin", "employee", "mixed", "locked", "unconfirmed", "deleted" })
        {
            var email = state + "@example.invalid";
            var roles = state switch
            {
                "admin" => new[] { XaquiamuniRoles.Administrador },
                "employee" => new[] { XaquiamuniRoles.Funcionario },
                "mixed" => new[] { XaquiamuniRoles.Cliente, XaquiamuniRoles.Administrador },
                _ => new[] { XaquiamuniRoles.Cliente }
            };
            google.Subject = state;
            var userId = await CreateUser(loginOnly, email, roles);
            await using (var scope = loginOnly.Services.CreateAsyncScope())
            {
                var manager = scope.ServiceProvider.GetRequiredService<UserManager<XaquiamuniUser>>();
                var user = (await manager.FindByIdAsync(userId.ToString()))!;
                Assert.True((await manager.AddLoginAsync(user, new UserLoginInfo("Google", state, "Google"))).Succeeded);
                if (state == "locked")
                    Assert.True((await manager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddMinutes(5))).Succeeded);
                if (state == "unconfirmed")
                {
                    user.EmailConfirmed = false;
                    Assert.True((await manager.UpdateAsync(user)).Succeeded);
                }
                if (state == "deleted")
                    Assert.True((await manager.DeleteAsync(user)).Succeeded);
            }
            var callback = await Authorize(remote, await Post(browser, GoogleAuthentication.Start));
            using var rejected = await browser.GetAsync(callback.PathAndQuery);
            Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
            Assert.Contains("google_login_unavailable", await rejected.Content.ReadAsStringAsync());
        }
        await using var context = db.CreateVerificationContext();
        Assert.Equal(5, await context.Users.CountAsync());
    }

    private static async Task<Guid> CreateUser(WebApplicationFactory<Program> factory, string email, string[]? roles = null)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<XaquiamuniUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        roles ??= [XaquiamuniRoles.Cliente];
        foreach (var role in roles)
            if (!await roleManager.RoleExistsAsync(role))
                Assert.True((await roleManager.CreateAsync(new IdentityRole<Guid>(role))).Succeeded);
        var user = new XaquiamuniUser { UserName = email, Email = email, EmailConfirmed = true, LockoutEnabled = true };
        var created = await manager.CreateAsync(user, Password);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Code)));
        Assert.True((await manager.AddToRolesAsync(user, roles)).Succeeded);
        return user.Id;
    }

    private static async Task LocalLogin(HttpClient browser, string email)
    {
        using var response = await Post(browser, AuthEndpoints.LoginEndpoint,
            JsonContent.Create(new { email, senha = Password }));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    private static Task<HttpResponseMessage> Link(HttpClient browser, string password = Password) =>
        Post(browser, GoogleAuthentication.LinkStart,
            new FormUrlEncodedContent(new Dictionary<string, string> { ["password"] = password }));

    private static async Task<HttpResponseMessage> Post(HttpClient browser, string path, HttpContent? body = null)
    {
        var csrf = await browser.GetFromJsonAsync<Dictionary<string, string>>(AntiforgeryConfiguration.TokenEndpoint);
        using var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = body };
        request.Headers.Add(AntiforgeryConfiguration.HeaderName, csrf!["requestToken"]);
        return await browser.SendAsync(request);
    }

    private static async Task<Uri> Authorize(HttpClient remote, HttpResponseMessage challenge, bool expectAccountSelection = false)
    {
        using (challenge)
        {
            Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
            if (expectAccountSelection)
                Assert.Contains("prompt=select_account", challenge.Headers.Location!.Query);
            using var completed = await remote.GetAsync(challenge.Headers.Location);
            return completed.Headers.Location!;
        }
    }

    private static HttpClient Browser(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    private static WebApplicationFactory<Program> CreateFactory(SqlServerTestDatabase db, GoogleOidcTestProvider google,
        bool linking = true, bool linkedLogin = true, TimeProvider? clock = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:SqlServer", db.ConexaoIsolada);
            builder.UseSetting("Authentication:Google:Enabled", "true");
            builder.UseSetting("Authentication:Google:LinkingEnabled", linking.ToString());
            builder.UseSetting("Authentication:Google:LinkedLoginEnabled", linkedLogin.ToString());
            builder.UseSetting("Authentication:Google:PublicOrigin", "https://localhost");
            builder.UseSetting("Authentication:Google:ClientId", GoogleOidcTestProvider.ClientId);
            builder.UseSetting("Authentication:Google:ClientSecret", GoogleOidcTestProvider.ClientSecret);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IHostedService>();
                if (clock is not null)
                    services.Replace(ServiceDescriptor.Singleton(clock));
                services.Configure<OpenIdConnectOptions>(GoogleAuthentication.Scheme, options =>
                    ((DelegatingHandler)options.BackchannelHttpHandler!).InnerHandler = google);
            });
        });

    private sealed class TestClock : TimeProvider
    {
        internal TimeSpan Offset { get; set; }
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.Add(Offset);
    }
}
