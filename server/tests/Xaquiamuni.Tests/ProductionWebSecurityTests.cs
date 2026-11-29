using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xaquiamuni.Api.Autenticacao;
using Xaquiamuni.Infraestrutura;
using Xaquiamuni.Infraestrutura.Identidade;

namespace Xaquiamuni.Tests;

public sealed class ProductionWebSecurityTests
{
    [Theory]
    [InlineData("AllowedHosts", "*")]
    [InlineData("AllowedHosts", "*.azurewebsites.net")]
    [InlineData("ReverseProxy:KnownProxies:0", "0.0.0.0")]
    [InlineData("ReverseProxy:KnownNetworks:0", "0.0.0.0/0")]
    [InlineData("ReverseProxy:ForwardLimit", "0")]
    [InlineData("ReverseProxy:ForwardLimit", "6")]
    [InlineData("ASPNETCORE_FORWARDEDHEADERS_ENABLED", "true")]
    [InlineData("DataProtection:ApplicationName", null)]
    [InlineData("DataProtection:KeyRingBlobUri", "https://sample.blob.core.windows.net/ring/file?sig=synthetic-secret")]
    [InlineData("DataProtection:KeyRingBlobUri", "https://sample.blob.core.windows.net/ring")]
    [InlineData("DataProtection:KeyVaultKeyUri", "https://sample.vault.azure.net/keys/key/version")]
    [InlineData("DataProtection:KeyVaultKeyUri", "https://sample.vault.azure.net/keys/key?synthetic-secret")]
    [InlineData("DataProtection:ManagedIdentityClientId", "synthetic-secret")]
    public void RejectsInvalidSettingsWithoutValues(string setting, string? value)
    {
        var config = Settings();
        config[setting] = value;
        var error = Assert.Throws<InvalidOperationException>(() => ProductionWebSecurity.Read(config));
        Assert.Contains(setting.Replace(":0", ""), error.Message);
        Assert.DoesNotContain("synthetic-secret", error.ToString());
    }

    [Fact]
    public async Task CookiesAntiforgeryAndIdentityTokensSurviveHostRestart()
    {
        var directory = Directory.CreateTempSubdirectory("xaquiamuni-keyring-");
        var user = new XaquiamuniUser { Id = Guid.NewGuid(), SecurityStamp = Guid.NewGuid().ToString("N") };
        try
        {
            string cookies;
            string resetToken;
            string antiforgery;
            await using (var first = await StartKeyRingHost(directory, user))
            {
                using var client = first.GetTestClient();
                using var response = await client.PostAsync("https://localhost/issue", null);
                response.EnsureSuccessStatusCode();
                cookies = string.Join("; ", response.Headers.GetValues("Set-Cookie").Select(value => value.Split(';')[0]));
                var issued = (await response.Content.ReadFromJsonAsync<IssuedTokens>())!;
                resetToken = issued.PasswordReset;
                antiforgery = issued.Antiforgery;
            }

            await using var second = await StartKeyRingHost(directory, user);
            using var secondClient = second.GetTestClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://localhost/validate");
            request.Headers.Add("Cookie", cookies);
            request.Headers.Add(AntiforgeryConfiguration.HeaderName, antiforgery);
            using var accepted = await secondClient.SendAsync(request);
            Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);

            await using var scope = second.Services.CreateAsyncScope();
            var manager = scope.ServiceProvider.GetRequiredService<UserManager<XaquiamuniUser>>();
            Assert.True(await manager.VerifyUserTokenAsync(user, manager.Options.Tokens.PasswordResetTokenProvider,
                UserManager<XaquiamuniUser>.ResetPasswordTokenPurpose, resetToken));
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            Assert.False(await manager.VerifyUserTokenAsync(user, manager.Options.Tokens.PasswordResetTokenProvider,
                UserManager<XaquiamuniUser>.ResetPasswordTokenPurpose, resetToken));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed record IssuedTokens(string Antiforgery, string PasswordReset);

    private static async Task<WebApplication> StartKeyRingHost(DirectoryInfo directory, XaquiamuniUser user)
    {
        const string cookieScheme = "keyring-test";
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.UseTestServer();
        builder.Services.AddDataProtection().PersistKeysToFileSystem(directory).SetApplicationName("keyring-test");
        builder.Services.AddInfrastructureServices(new ConfigurationBuilder().Build());
        builder.Services.AddXaquiamuniAntiforgery();
        builder.Services.AddAuthentication(cookieScheme).AddCookie(cookieScheme);
        builder.Services.AddAuthorization();
        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapPost("/issue", async (HttpContext context, IAntiforgery csrf, UserManager<XaquiamuniUser> manager) =>
        {
            var principal = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())], cookieScheme));
            context.User = principal;
            await context.SignInAsync(cookieScheme, principal);
            return new IssuedTokens(csrf.GetAndStoreTokens(context).RequestToken!,
                await manager.GeneratePasswordResetTokenAsync(user));
        });
        app.MapPost("/validate", () => Results.NoContent()).RequireAuthorization().RequireXaquiamuniAntiforgery();
        await app.StartAsync();
        return app;
    }

    [Fact]
    public void RegistersAzureKeyRingAndEncryptorWithoutConnectivityCheck()
    {
        var config = Settings();
        config["DataProtection:ManagedIdentityClientId"] = Guid.NewGuid().ToString("D");
        var security = ProductionWebSecurity.Read(config);
        var services = new ServiceCollection().AddLogging();
        security.ConfigureKeyRing(services.AddDataProtection());
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<KeyManagementOptions>>().Value;
        Assert.Contains("AzureBlob", options.XmlRepository!.GetType().Name);
        Assert.Contains("AzureKeyVault", options.XmlEncryptor!.GetType().Name);
        Assert.Equal(security.ApplicationName, provider.GetRequiredService<IOptions<DataProtectionOptions>>().Value.ApplicationDiscriminator);
    }

    [Theory]
    [InlineData(1, "192.0.2.10", "203.0.113.5", "https", "203.0.113.5", "https")]
    [InlineData(1, "192.0.2.99", "203.0.113.5", "https", "192.0.2.99", "http")]
    [InlineData(1, "192.0.2.10", "203.0.113.9, 192.0.2.11", "http, https", "192.0.2.11", "https")]
    [InlineData(2, "192.0.2.10", "203.0.113.9, 192.0.2.11", "https, https", "203.0.113.9", "https")]
    [InlineData(2, "192.0.2.10", "203.0.113.9, 203.0.113.8", "http, https", "203.0.113.8", "https")]
    public async Task OnlyTrustedHopsSetEffectiveClientAndScheme(int limit, string peer, string forwarded, string proto,
        string expectedIp, string expectedScheme)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        var config = Settings();
        config["ReverseProxy:ForwardLimit"] = limit.ToString(System.Globalization.CultureInfo.InvariantCulture);
        config["ReverseProxy:KnownProxies:1"] = "192.0.2.11";
        var security = ProductionWebSecurity.Read(config);
        builder.Services.Configure<ForwardedHeadersOptions>(security.ConfigureForwarding);
        builder.Services.AddHttpsRedirection(options => options.HttpsPort = 443);
        await using var app = builder.Build();
        app.UseForwardedHeaders();
        app.Use(async (context, next) =>
        {
            Assert.Equal(expectedIp, context.Connection.RemoteIpAddress!.ToString());
            Assert.Equal(expectedScheme, context.Request.Scheme);
            Assert.Equal("upstream.invalid", context.Request.Host.Value);
            await next(context);
        });
        app.UseHttpsRedirection();
        app.Run(_ => Task.CompletedTask);
        await app.StartAsync();
        var result = await app.GetTestServer().SendAsync(context =>
        {
            context.Features.Set<IHttpConnectionFeature>(new HttpConnectionFeature { RemoteIpAddress = IPAddress.Parse(peer) });
            context.Request.Scheme = "http";
            context.Request.Host = new HostString("upstream.invalid");
            context.Request.Headers["X-Forwarded-For"] = forwarded;
            context.Request.Headers["X-Forwarded-Proto"] = proto;
            context.Request.Headers["X-Forwarded-Host"] = "untrusted.invalid";
        });
        Assert.Equal(expectedScheme == "https" ? 200 : 307, result.Response.StatusCode);
    }

    [Fact]
    public void CompatibleProvidersRestoreProtectedPayloadAndRejectIsolatedOrUnavailableRings()
    {
        var directory = Directory.CreateTempSubdirectory("xaquiamuni-keyring-");
        var isolated = Directory.CreateTempSubdirectory("xaquiamuni-keyring-");
        try
        {
            var first = Create(directory, "staging");
            var original = first.CreateProtector("restart");
            var protectedPayload = original.Protect("synthetic");
            Assert.Equal("synthetic", Create(directory, "staging").CreateProtector("restart").Unprotect(protectedPayload));
            Assert.ThrowsAny<CryptographicException>(() => Create(directory, "production").CreateProtector("restart").Unprotect(protectedPayload));
            Assert.ThrowsAny<CryptographicException>(() => Create(isolated, "staging").CreateProtector("restart").Unprotect(protectedPayload));
            var invalidRepository = Path.Combine(directory.FullName, "file-instead-of-directory");
            File.WriteAllText(invalidRepository, "");
            Assert.ThrowsAny<CryptographicException>(() => Create(new DirectoryInfo(invalidRepository), "staging")
                .CreateProtector("restart").Protect("synthetic"));
        }
        finally
        {
            directory.Delete(recursive: true);
            isolated.Delete(recursive: true);
        }
    }

    private static IDataProtectionProvider Create(DirectoryInfo directory, string application) =>
        DataProtectionProvider.Create(directory, builder => builder.SetApplicationName(application));

    private static IConfigurationRoot Settings() => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?>
        {
            ["AllowedHosts"] = "api.example.invalid;api-staging.example.invalid",
            ["ReverseProxy:KnownProxies:0"] = "192.0.2.10",
            ["DataProtection:ApplicationName"] = "xaquiamuni-staging",
            ["DataProtection:KeyRingBlobUri"] = "https://sample.blob.core.windows.net/keyring/keys.xml",
            ["DataProtection:KeyVaultKeyUri"] = "https://sample.vault.azure.net/keys/xaquiamuni",
        }).Build();
}
