using System.Diagnostics;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xaquiamuni.Infraestrutura;

namespace Xaquiamuni.Tests;

public sealed class ProductionConfigurationTests
{
    private const string Sql = "ConnectionStrings:SqlServer";
    private const string Origin = "EmailConfirmation:PublicFrontendBaseUrl";
    private const string RemoteSql = "Server=tcp:sql.private.example,1433;Database=StoreStaging;Authentication=Active Directory Managed Identity;Encrypt=Mandatory;TrustServerCertificate=False";
    private const string Marker = "F1412_SECRET_MARKER";

    [Fact]
    public void AcceptsManagedIdentityAndStagingOriginWithoutPasswords()
    {
        ProductionConfiguration.Validate(Configuration(ValidSettings()));
    }

    [Theory]
    [InlineData(Sql, null)]
    [InlineData(Sql, "")]
    [InlineData(Sql, "Server=remote;malformed=F1412_SECRET_MARKER")]
    [InlineData(Sql, "Server=tcp:sql.private.example;Encrypt=True")]
    [InlineData(Sql, @"Server=.\SQLEXPRESS;Database=Store;Encrypt=True")]
    [InlineData(Sql, "Server=tcp:localhost,1433;Database=Store;Encrypt=True")]
    [InlineData(Sql, "Server=tcp:[::1],1433;Database=Store;Encrypt=True")]
    [InlineData(Sql, "Server=remote;Database=XaquiamuniDev;Encrypt=True")]
    [InlineData(Sql, "Server=remote;Database=Xaquiamuni_IntegrationTest_Test;Encrypt=True")]
    [InlineData(Sql, "Server=remote;Database=Store;Encrypt=False")]
    [InlineData(Sql, "Server=remote;Database=Store;Encrypt=True;TrustServerCertificate=True")]
    [InlineData("CpfProtection:CurrentEncryptionKeyVersion", null)]
    [InlineData("CpfProtection:CurrentFingerprintKeyVersion", null)]
    [InlineData("CpfProtection:CurrentFingerprintKeyVersion", "unknown")]
    [InlineData("CpfProtection:EncryptionKeys:v1", null)]
    [InlineData("CpfProtection:FingerprintKeys:v1", null)]
    [InlineData("CpfProtection:EncryptionKeys:old", Marker)]
    [InlineData("CpfProtection:EncryptionKeys:old", "AQID")]
    [InlineData(Origin, null)]
    [InlineData(Origin, "http://xaq-staging.vercel.app")]
    [InlineData(Origin, "https://localhost")]
    [InlineData(Origin, "https://127.0.0.1")]
    [InlineData(Origin, "https://station.local")]
    [InlineData(Origin, "https://192.168.0.1")]
    [InlineData(Origin, "https://username:F1412_SECRET_MARKER@xaq-staging.vercel.app")]
    [InlineData(Origin, "https://xaq-staging.vercel.app/path")]
    [InlineData(Origin, "https://xaq-staging.vercel.app/path/..")]
    [InlineData(Origin, "https://xaq-staging.vercel.app/?secret=F1412_SECRET_MARKER")]
    [InlineData(Origin, "https://xaq-staging.vercel.app/#F1412_SECRET_MARKER")]
    [InlineData("ResendEmail:ApiKey", null)]
    [InlineData("ResendEmail:ApiKey", "Bearer F1412_SECRET_MARKER")]
    [InlineData("ResendEmail:FromEmail", "F1412_SECRET_MARKER")]
    [InlineData("ResendEmail:Enabled", "false")]
    [InlineData("EmailOutboxWorker:Enabled", "false")]
    [InlineData("EmailOutboxWorker:BatchSize", Marker)]
    [InlineData("ExpiracaoPedidosWorker:Enabled", "false")]
    [InlineData("ExpiracaoPedidosWorker:CycleInterval", Marker)]
    [InlineData("ConsultaCep:Provedor", "Mapas")]
    [InlineData("ConsultaCep:Indisponiveis:0", "99999999")]
    [InlineData("EntregaCheckout:MunicipiosPorCep:0", "simulated")]
    [InlineData("CorreiosManual:MunicipiosPorCep:0", "simulated")]
    public void RejectsUnsafeConfigurationWithoutDisclosingValues(string key, string? value)
    {
        var settings = ValidSettings();
        settings[key] = value;

        var exception = Assert.Throws<InvalidOperationException>(
            () => ProductionConfiguration.Validate(Configuration(settings)));

        var diagnosticKey = key.StartsWith("CpfProtection:", StringComparison.Ordinal) ? "CpfProtection"
            : key.EndsWith(":0", StringComparison.Ordinal) ? key[..^2]
            : value == Marker && key.Contains("Worker:", StringComparison.Ordinal) ? key.Split(':')[0]
            : key;
        Assert.Contains(diagnosticKey, exception.Message);
        Assert.DoesNotContain(Marker, exception.ToString());
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void RejectsReusedCpfKeyAcrossActiveAndHistoricalSets()
    {
        var settings = ValidSettings();
        settings["CpfProtection:FingerprintKeys:old"] = settings["CpfProtection:EncryptionKeys:v1"];

        var exception = Assert.Throws<InvalidOperationException>(
            () => ProductionConfiguration.Validate(Configuration(settings)));

        Assert.Contains("independent", exception.Message);
    }

    [Theory]
    [InlineData(Sql, "", Sql)]
    [InlineData(Sql, "Server=remote;Password=F1412_SECRET_MARKER;Invalid=F1412_SECRET_MARKER", Sql)]
    [InlineData("CpfProtection:EncryptionKeys:old", Marker, "CpfProtection")]
    [InlineData(Origin, "https://user:F1412_SECRET_MARKER@staging.vercel.app", Origin)]
    [InlineData("ResendEmail:ApiKey", "Bearer F1412_SECRET_MARKER", "ResendEmail:ApiKey")]
    [InlineData("ResendEmail:Enabled", "false", "ResendEmail:Enabled")]
    [InlineData("EmailOutboxWorker:Enabled", Marker, "EmailOutboxWorker")]
    [InlineData("EmailOutboxWorker:BatchSize", "0", "EmailOutboxWorker:BatchSize")]
    [InlineData("EmailOutboxWorker:CycleInterval", "00:10:00", "EmailOutboxWorker:CycleInterval")]
    [InlineData("ExpiracaoPedidosWorker:BatchSize", "101", "ExpiracaoPedidosWorker:BatchSize")]
    [InlineData("ExpiracaoPedidosWorker:CycleInterval", "00:00:01", "ExpiracaoPedidosWorker:CycleInterval")]
    [InlineData("ExpiracaoPedidosWorker:MaxPagesPerCycle", "0", "ExpiracaoPedidosWorker:MaxPagesPerCycle")]
    [InlineData("Estoque:Calendario:TimeZoneId", Marker, "Estoque:Calendario:TimeZoneId")]
    [InlineData("AllowedHosts", "*", "AllowedHosts")]
    [InlineData("DataProtection:KeyVaultKeyUri", "https://vault.vault.azure.net/keys/key?sig=F1412_SECRET_MARKER", "DataProtection:KeyVaultKeyUri")]
    public async Task ApiProcessFailsBeforeListening(string key, string value, string diagnostic)
    {
        var settings = ValidSettings();
        settings[key] = value;
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        start.ArgumentList.Add(typeof(Program).Assembly.Location);

        foreach (var pair in settings)
            start.Environment[pair.Key.Replace(":", "__", StringComparison.Ordinal)] = pair.Value;
        start.Environment["DOTNET_ENVIRONMENT"] = Environments.Production;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = Environments.Production;
        start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:0";
        start.Environment["DOTNET_DbgEnableMiniDump"] = "0";

        using var process = Process.Start(start)!;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        finally
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                await process.WaitForExitAsync();
            }
        }

        var output = await stdout + await stderr;
        Assert.NotEqual(0, process.ExitCode);
        Assert.Contains(diagnostic, output);
        Assert.DoesNotContain(Marker, output);
        Assert.DoesNotContain("Now listening on", output, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(RemoteSql, output);
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public async Task NonProductionStartsWithoutProductionCredentials(string environment)
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { [Sql] = "", ["ConsultaCep:Provedor"] = "Mapas" }));
            builder.ConfigureTestServices(services =>
            {
                var worker = services.Single(item => item.ServiceType == typeof(IHostedService)
                    && item.ImplementationType?.Name == "LimpezaImagensProdutoBackgroundService");
                services.Remove(worker);
            });
        });
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var health = await client.GetAsync("/health");
        Assert.True(health.IsSuccessStatusCode);
    }

    [Fact]
    public async Task ProductionStartsWithStructuralSettingsAndWorkersIsolated()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Production);
            foreach (var pair in ValidSettings())
                builder.UseSetting(pair.Key, pair.Value);
            builder.ConfigureTestServices(services =>
            {
                var workers = services.Where(item => item.ServiceType == typeof(IHostedService)
                    && item.ImplementationType?.Name is "LimpezaImagensProdutoBackgroundService"
                        or "ExpiracaoPedidosBackgroundService" or "EmailOutboxBackgroundService").ToArray();
                Assert.Equal(3, workers.Length);
                foreach (var worker in workers)
                    services.Remove(worker);
                services.AddDataProtection().UseEphemeralDataProtectionProvider();
                services.PostConfigure<KeyManagementOptions>(options =>
                {
                    options.XmlRepository = new TestKeyRepository();
                    options.XmlEncryptor = null;
                });
            });
        });
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://api.example.invalid") });
        using var health = await client.GetAsync("/health");
        Assert.True(health.IsSuccessStatusCode);
        using var invalidHost = await client.GetAsync("https://unexpected.example.invalid/health");
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, invalidHost.StatusCode);
    }

    private sealed class TestKeyRepository : Microsoft.AspNetCore.DataProtection.Repositories.IXmlRepository
    {
        private readonly List<System.Xml.Linq.XElement> elements = [];
        public IReadOnlyCollection<System.Xml.Linq.XElement> GetAllElements() => elements.ToArray();
        public void StoreElement(System.Xml.Linq.XElement element, string friendlyName) => elements.Add(element);
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();

    private static Dictionary<string, string?> ValidSettings() => new()
    {
        [Sql] = RemoteSql,
        [Origin] = "https://xaq-staging.vercel.app/",
        ["CpfProtection:CurrentEncryptionKeyVersion"] = "v1",
        ["CpfProtection:EncryptionKeys:v1"] = Convert.ToBase64String(new byte[32]),
        ["CpfProtection:CurrentFingerprintKeyVersion"] = "v1",
        ["CpfProtection:FingerprintKeys:v1"] = Convert.ToBase64String(Enumerable.Repeat((byte)1, 32).ToArray()),
        ["ResendEmail:Enabled"] = "true",
        ["ResendEmail:ApiKey"] = "synthetic_test_token",
        ["ResendEmail:FromEmail"] = "sender@example.invalid",
        ["EmailOutboxWorker:Enabled"] = "true",
        ["ExpiracaoPedidosWorker:Enabled"] = "true",
        ["AllowedHosts"] = "api.example.invalid",
        ["ReverseProxy:KnownProxies:0"] = "192.0.2.10",
        ["DataProtection:ApplicationName"] = "xaquiamuni-tests",
        ["DataProtection:KeyRingBlobUri"] = "https://sample.blob.core.windows.net/keyring/keys.xml",
        ["ProductImages:Storage:Provider"] = "AzureBlob",
        ["ProductImages:Storage:ContainerUri"] = "https://sample.blob.core.windows.net/images",
        ["DataProtection:KeyVaultKeyUri"] = "https://sample.vault.azure.net/keys/xaquiamuni",
    };
}
