using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xaquiamuni.Api.Autenticacao;

namespace Xaquiamuni.Tests;

public class GoogleAuthenticationTests
{
    private const string Prefix = "Authentication:Google:";
    private const string BaseAddress = "https://localhost";
    private const string TemporaryCookie = "__Secure-Xaquiamuni.GoogleTemporary";

    [Fact]
    public async Task DisabledByDefault_DoesNotMapAnyGoogleEndpoint()
    {
        using var factory = CreateFactory();
        using var browser = Browser(factory);
        using var start = await browser.PostAsync(GoogleAuthentication.Start, null);
        using var callback = await browser.GetAsync(GoogleAuthentication.Callback);
        using var complete = await browser.GetAsync(GoogleAuthentication.Complete);
        Assert.Equal(HttpStatusCode.NotFound, start.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, callback.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, complete.StatusCode);
    }

    [Theory]
    [InlineData("Enabled", "invalid")]
    [InlineData("ClientId", null)]
    [InlineData("ClientId", "invalid")]
    [InlineData("ClientSecret", null)]
    [InlineData("ClientSecret", "embedded private value")]
    [InlineData("PublicOrigin", null)]
    [InlineData("PublicOrigin", "http://localhost")]
    [InlineData("PublicOrigin", "https://user:secret@localhost")]
    [InlineData("PublicOrigin", "https://localhost/path")]
    [InlineData("PublicOrigin", "https://localhost//")]
    [InlineData("PublicOrigin", "https://localhost/?secret=value")]
    [InlineData("PublicOrigin", "https://localhost/#secret")]
    [InlineData("UpstreamHost", "https://api.example.invalid")]
    [InlineData("RegistrationEnabled", "true")]
    [InlineData("LinkingEnabled", "invalid-flag")]
    [InlineData("LinkedLoginEnabled", "invalid-flag")]
    public void InvalidConfiguration_IsRejectedWithoutEchoingValues(string key, string? value)
    {
        var configuration = EnabledConfiguration();
        configuration[Prefix + key] = value;
        var failure = Assert.Throws<InvalidOperationException>(() =>
            GoogleAuthentication.Read(new ConfigurationBuilder().AddInMemoryCollection(configuration).Build()));
        if (value is not null)
            Assert.DoesNotContain(value, failure.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(GoogleOidcTestProvider.ClientSecret, failure.Message);
    }

    [Fact]
    public void RuntimeConfiguration_CannotReplaceGoogleProvider()
    {
        var configuration = EnabledConfiguration();
        configuration[Prefix + "Authority"] = "https://fake.example.invalid";
        configuration[Prefix + "MetadataAddress"] = "https://fake.example.invalid/discovery";
        using var factory = CreateFactory(configuration);
        var options = factory.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>()
            .Get(GoogleAuthentication.Scheme);
        Assert.Equal(GoogleOidcTestProvider.Issuer, options.Authority);
        Assert.StartsWith(GoogleOidcTestProvider.Issuer + "/", options.MetadataAddress);
        Assert.True(options.RequireHttpsMetadata);
        Assert.False(options.SaveTokens);
        Assert.Equal(TimeSpan.FromSeconds(5), options.BackchannelTimeout);
    }

    [Theory]
    [InlineData("")]
    [InlineData("multiple-valid")]
    public async Task ValidFlow_UsesTemporaryCookieAndLeavesLocalIdentityAnonymous(string fault)
    {
        using var provider = new GoogleOidcTestProvider(fault);
        using var factory = CreateFactory(EnabledConfiguration(), provider);
        using var browser = Browser(factory);
        using var remote = new HttpClient(provider, disposeHandler: false);
        using var start = await Start(browser, "/checkout");
        Assert.True(start.Headers.Location?.IsAbsoluteUri == true,
            $"Challenge: {start.StatusCode} {await start.Content.ReadAsStringAsync()}");
        using var authorized = await remote.GetAsync(start.Headers.Location);
        using var callback = await browser.GetAsync(authorized.Headers.Location!.PathAndQuery);

        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.Equal(GoogleAuthentication.Complete, callback.Headers.Location!.ToString());
        Assert.Equal("no-referrer", callback.Headers.GetValues("Referrer-Policy").Single());
        Assert.True(callback.Headers.CacheControl!.NoStore);
        var cookies = Cookies(callback);
        var temporary = Assert.Single(cookies, cookie => cookie.StartsWith(TemporaryCookie + "="));
        Assert.Contains("httponly", temporary);
        Assert.Contains("secure", temporary);
        Assert.Contains("path=" + GoogleAuthentication.Complete, temporary);
        var cookieOptions = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(GoogleAuthentication.ExternalScheme);
        var ticket = cookieOptions.TicketDataFormat.Unprotect(temporary.Split(';')[0][(TemporaryCookie.Length + 1)..])!;
        Assert.Equal("synthetic-subject", ticket.Principal.FindFirst("sub")!.Value);
        Assert.Empty(ticket.Properties.GetTokens());
        Assert.All(ticket.Principal.Claims, claim => Assert.Contains(claim.Type,
            new[] { "sub", "email", "email_verified", "name" }));
        Assert.Contains(cookies, cookie => cookie.Contains("GoogleNonce.") && cookie.Contains("expires="));
        Assert.Contains(cookies, cookie => cookie.Contains("GoogleCorrelation.") && cookie.Contains("expires="));
        AssertNoLocalSession(callback);

        using var complete = await browser.GetAsync(GoogleAuthentication.Complete);
        Assert.Equal(HttpStatusCode.Redirect, complete.StatusCode);
        Assert.Equal("/checkout", complete.Headers.Location!.ToString());
        Assert.Contains(Cookies(complete), cookie => cookie.StartsWith(TemporaryCookie + "=;"));
        AssertNoLocalSession(complete);

        using var replay = await browser.GetAsync(authorized.Headers.Location.PathAndQuery);
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        Assert.Equal(1, provider.ExchangeCount);
        using var completedAgain = await browser.GetAsync(GoogleAuthentication.Complete);
        Assert.Equal(HttpStatusCode.BadRequest, completedAgain.StatusCode);
        using var publicMe = await browser.GetAsync(AuthEndpoints.MeEndpoint);
        using var adminMe = await browser.GetAsync(AdminAuthEndpoints.MeEndpoint);
        Assert.Equal(HttpStatusCode.Unauthorized, publicMe.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, adminMe.StatusCode);
    }

    [Theory]
    [InlineData("issuer", 400, 1)]
    [InlineData("audience", 400, 1)]
    [InlineData("audience-slash", 400, 1)]
    [InlineData("signature", 400, 1)]
    [InlineData("expired", 400, 1)]
    [InlineData("nonce", 400, 1)]
    [InlineData("state", 400, 0)]
    [InlineData("correlation", 400, 0)]
    [InlineData("azp", 400, 1)]
    [InlineData("multiple", 400, 1)]
    [InlineData("pkce", 400, 1)]
    [InlineData("cancel", 400, 0)]
    [InlineData("timeout", 503, 1)]
    [InlineData("unavailable", 503, 1)]
    public async Task InvalidFlow_ReturnsSanitizedFailureAndNoSession(string fault, int status, int exchanges)
    {
        using var provider = new GoogleOidcTestProvider(fault);
        using var factory = CreateFactory(EnabledConfiguration(), provider, fault == "timeout");
        using var browser = Browser(factory);
        using var browserWithoutCookies = Browser(factory);
        using var remote = new HttpClient(provider, disposeHandler: false);
        using var start = await Start(browser, "/");
        Assert.True(start.Headers.Location?.IsAbsoluteUri == true,
            $"Challenge: {start.StatusCode} {await start.Content.ReadAsStringAsync()}");
        using var authorized = await remote.GetAsync(start.Headers.Location);
        var callbackBrowser = fault == "correlation" ? browserWithoutCookies : browser;
        using var callback = await callbackBrowser.GetAsync(authorized.Headers.Location!.PathAndQuery);
        Assert.Equal(status, (int)callback.StatusCode);
        Assert.Equal(exchanges, provider.ExchangeCount);
        Assert.Equal(string.Empty, await callback.Content.ReadAsStringAsync());
        Assert.Contains(Cookies(callback), cookie => cookie.StartsWith(TemporaryCookie + "=;"));
        AssertNoLocalSession(callback);
        using var complete = await browser.GetAsync(GoogleAuthentication.Complete);
        Assert.Equal(HttpStatusCode.BadRequest, complete.StatusCode);
    }

    [Theory]
    [InlineData("//evil.example.invalid")]
    [InlineData("/\\evil.example.invalid")]
    [InlineData("https://evil.example.invalid")]
    [InlineData("/checkout?next=//evil.example.invalid")]
    [InlineData("/admin")]
    public async Task Start_RequiresAntiforgeryAndRejectsUnsafeReturnPath(string destination)
    {
        using var factory = CreateFactory(EnabledConfiguration());
        using var browser = Browser(factory);
        using var withoutToken = await browser.PostAsync(GoogleAuthentication.Start, null);
        using var invalidReturn = await Start(browser, destination);
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidReturn.StatusCode);
        Assert.Null(invalidReturn.Headers.Location);
    }

    [Fact]
    public async Task Callback_RejectsNonCanonicalHostAndMethod()
    {
        using var factory = CreateFactory(EnabledConfiguration());
        using var browser = Browser(factory);
        using var wrongHost = await browser.GetAsync("https://other.example.invalid" + GoogleAuthentication.Callback);
        using var wrongMethod = await browser.PostAsync(GoogleAuthentication.Callback, null);
        Assert.Equal(HttpStatusCode.BadRequest, wrongHost.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, wrongMethod.StatusCode);
    }

    [Fact]
    public async Task ReverseProxyHost_UsesCanonicalCallbackForChallengeAndCodeExchange()
    {
        var settings = EnabledConfiguration();
        settings[Prefix + "UpstreamHost"] = "api.example.invalid";
        using var provider = new GoogleOidcTestProvider();
        using var factory = CreateFactory(settings, provider);
        using var browser = Browser(factory);
        using var upstream = Browser(factory);
        upstream.DefaultRequestHeaders.Host = "api.example.invalid";
        using var remote = new HttpClient(provider, disposeHandler: false);
        using var start = await Start(upstream, "/");
        Assert.Equal(HttpStatusCode.Redirect, start.StatusCode);
        using var authorized = await remote.GetAsync(start.Headers.Location);
        using var callback = await upstream.GetAsync(authorized.Headers.Location!.PathAndQuery);
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        using var complete = await upstream.GetAsync(GoogleAuthentication.Complete);
        Assert.Equal(HttpStatusCode.Redirect, complete.StatusCode);
        using var unlistedHost = await browser.GetAsync("https://unlisted.example.invalid" + GoogleAuthentication.Callback);
        Assert.Equal(HttpStatusCode.BadRequest, unlistedHost.StatusCode);
    }

    [Fact]
    public async Task Logs_DoNotRecordCallbackQueryOrCredentials()
    {
        using var logs = new LogCapture();
        using var provider = new GoogleOidcTestProvider("unavailable");
        using var factory = CreateFactory(EnabledConfiguration(), provider, logs: logs);
        using var browser = Browser(factory);
        using var remote = new HttpClient(provider, disposeHandler: false);
        using var start = await Start(browser, "/");
        using var authorized = await remote.GetAsync(start.Headers.Location);
        using var callback = await browser.GetAsync(authorized.Headers.Location!.PathAndQuery);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, callback.StatusCode);

        var parameters = QueryHelpers.ParseQuery(authorized.Headers.Location.Query);
        var output = string.Join('\n', logs.Messages);
        Assert.Contains("Provedor de autenticação externa indisponível.", output);
        Assert.DoesNotContain(parameters["code"].ToString(), output);
        Assert.DoesNotContain(parameters["state"].ToString(), output);
        Assert.DoesNotContain(GoogleOidcTestProvider.ClientSecret, output);
        Assert.DoesNotContain("GoogleCorrelation.", output);
    }

    private static async Task<HttpResponseMessage> Start(HttpClient browser, string destination)
    {
        var csrf = await browser.GetFromJsonAsync<Dictionary<string, string>>(AntiforgeryConfiguration.TokenEndpoint);
        using var request = new HttpRequestMessage(HttpMethod.Post,
            GoogleAuthentication.Start + "?returnUrl=" + Uri.EscapeDataString(destination));
        request.Headers.Add(AntiforgeryConfiguration.HeaderName, csrf!["requestToken"]);
        return await browser.SendAsync(request);
    }

    private static string[] Cookies(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToArray() : [];

    private static void AssertNoLocalSession(HttpResponseMessage response) =>
        Assert.DoesNotContain(Cookies(response), cookie =>
            cookie.StartsWith(AuthenticationConfiguration.CookieName + "="));

    private static Dictionary<string, string?> EnabledConfiguration() => new()
    {
        [Prefix + "Enabled"] = "true",
        [Prefix + "ClientId"] = GoogleOidcTestProvider.ClientId,
        [Prefix + "ClientSecret"] = GoogleOidcTestProvider.ClientSecret,
        [Prefix + "PublicOrigin"] = BaseAddress
    };

    private static HttpClient Browser(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(BaseAddress),
            AllowAutoRedirect = false
        });

    private static WebApplicationFactory<Program> CreateFactory(
        Dictionary<string, string?>? configuration = null, GoogleOidcTestProvider? provider = null,
        bool shortTimeout = false, LogCapture? logs = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:SqlServer", string.Empty);
            foreach (var (key, value) in configuration ?? [])
                builder.UseSetting(key, value);
            if (logs is not null)
                builder.ConfigureLogging(logging =>
                {
                    logging.AddFilter("Microsoft.AspNetCore", LogLevel.Information);
                    logging.AddProvider(logs);
                });
            if (provider is not null)
                builder.ConfigureTestServices(services =>
                    services.Configure<OpenIdConnectOptions>(GoogleAuthentication.Scheme, options =>
                    {
                        ((DelegatingHandler)options.BackchannelHttpHandler!).InnerHandler = provider;
                        if (shortTimeout)
                            options.BackchannelTimeout = TimeSpan.FromSeconds(1);
                    }));
        });

    private sealed class LogCapture : ILoggerProvider
    {
        internal ConcurrentQueue<string> Messages { get; } = new();
        public ILogger CreateLogger(string categoryName) => new Sink(Messages);
        public void Dispose() { }

        private sealed class Sink(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
                Func<TState, Exception?, string> formatter) =>
                messages.Enqueue(formatter(state, exception) + exception);
        }
    }
}
