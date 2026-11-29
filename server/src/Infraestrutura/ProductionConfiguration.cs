using System.Net;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Xaquiamuni.Infraestrutura.Autenticacao;
using Xaquiamuni.Infraestrutura.Outbox;
using Xaquiamuni.Infraestrutura.Pedidos;
using Xaquiamuni.Infraestrutura.Persistencia;
using Xaquiamuni.Infraestrutura.Seguranca;

namespace Xaquiamuni.Infraestrutura;

public static class ProductionConfiguration
{
    public static void Validate(IConfiguration configuration)
    {
        ValidateSql(configuration.GetConnectionString("SqlServer"));

        var cpf = Read<CpfProtectionOptions>(configuration, "CpfProtection");
        try
        {
            _ = new AesGcmCpfProtectionService(Options.Create(cpf));
        }
        catch (InvalidOperationException exception)
        {
            // This service emits fixed configuration diagnostics without key values.
            throw Invalid("CpfProtection (CurrentEncryptionKeyVersion, CurrentFingerprintKeyVersion, EncryptionKeys, FingerprintKeys)",
                exception.Message);
        }

        const string frontend = "EmailConfirmation:PublicFrontendBaseUrl";
        var origin = configuration[frontend]?.Trim();
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            || !uri.IsWellFormedOriginalString() || uri.Scheme != Uri.UriSchemeHttps
            || uri.HostNameType is not (UriHostNameType.Dns or UriHostNameType.IPv4 or UriHostNameType.IPv6)
            || uri.UserInfo.Length != 0
            || HasNonRootPath(origin!) || origin!.Contains('?') || origin.Contains('#')
            || uri.IsLoopback || IsLocalHost(uri.IdnHost.Trim('[', ']')) || IsPrivateAddress(uri.IdnHost.Trim('[', ']'))
            || uri.HostNameType == UriHostNameType.Dns && !uri.IdnHost.TrimEnd('.').Contains('.'))
        {
            throw Invalid(frontend, "Expected a non-local HTTPS origin with no credentials, path, query or fragment.");
        }

        var resend = Read<ResendEmailOptions>(configuration, "ResendEmail");
        var outbox = Read<EmailOutboxBackgroundServiceOptions>(configuration, "EmailOutboxWorker");
        if (!resend.Enabled)
            throw Invalid("ResendEmail:Enabled", "The email sender must be enabled in Production.");
        if (!ResendEmailOptionsValidation.IsApiKeyValid(resend.ApiKey))
            throw Invalid("ResendEmail:ApiKey", "Expected a non-empty sender token.");
        if (!ResendEmailOptionsValidation.IsFromEmailValid(resend.FromEmail))
            throw Invalid("ResendEmail:FromEmail", "Expected a valid sender email address.");
        if (!outbox.Enabled)
            throw Invalid("EmailOutboxWorker:Enabled", "The email outbox must be enabled in Production.");

        if (!Read<ExpiracaoPedidosWorkerOptions>(configuration, "ExpiracaoPedidosWorker").Enabled)
            throw Invalid("ExpiracaoPedidosWorker:Enabled", "Order expiration must be enabled in Production.");

        // Read typed settings before registration so conversion errors cannot expose input.
        _ = Read<PromocoesComerciaisOptions>(configuration, "PromocoesComerciais");
        var provider = configuration["ConsultaCep:Provedor"];
        if (!string.IsNullOrEmpty(provider) && !provider.Equals("ViaCEP", StringComparison.OrdinalIgnoreCase))
            throw Invalid("ConsultaCep:Provedor", "Production uses ViaCEP.");

        foreach (var simulated in new[]
        {
            "ConsultaCep:Indisponiveis", "EntregaCheckout:MunicipiosPorCep", "CorreiosManual:MunicipiosPorCep"
        })
        {
            var section = configuration.GetSection(simulated);
            if (!string.IsNullOrWhiteSpace(section.Value) || section.GetChildren().Any())
                throw Invalid(simulated, "Simulated postal data is not allowed in Production.");
        }
    }

    private static void ValidateSql(string? value)
    {
        const string setting = "ConnectionStrings:SqlServer";
        if (string.IsNullOrWhiteSpace(value))
            throw Invalid(setting, "A connection string is required.");

        SqlConnectionStringBuilder sql;
        try
        {
            sql = new SqlConnectionStringBuilder(value);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException)
        {
            throw Invalid(setting, "Invalid Microsoft.Data.SqlClient connection string.");
        }

        var server = sql.DataSource.Trim();
        var host = server.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase) ? server[4..] : server;
        host = host.Split('\\', ',')[0].Trim().Trim('[', ']');
        var database = sql.InitialCatalog.Trim();
        if (database.Length == 0)
            throw Invalid(setting, "Initial Catalog (Database) must explicitly identify the target.");
        if (host.Length == 0 || IsLocalHost(host) || host.StartsWith("(local", StringComparison.OrdinalIgnoreCase)
            || server.StartsWith("np:", StringComparison.OrdinalIgnoreCase)
            || server.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase)
            || server.StartsWith("admin:", StringComparison.OrdinalIgnoreCase)
            || sql.UserInstance || !string.IsNullOrWhiteSpace(sql.AttachDBFilename)
            || database.Equals("XaquiamuniDev", StringComparison.OrdinalIgnoreCase)
            || database.StartsWith("Xaquiamuni_IntegrationTest", StringComparison.OrdinalIgnoreCase)
            || database.StartsWith("Xaquiamuni_ResendTest", StringComparison.OrdinalIgnoreCase)
            || new[] { "master", "model", "msdb", "tempdb" }.Contains(database, StringComparer.OrdinalIgnoreCase))
        {
            throw Invalid(setting, "A remote, dedicated database outside local and test environments is required.");
        }

        if (sql.Encrypt != SqlConnectionEncryptOption.Mandatory && sql.Encrypt != SqlConnectionEncryptOption.Strict)
            throw Invalid(setting, "Encrypt must be Mandatory or Strict.");
        if (sql.TrustServerCertificate)
            throw Invalid(setting, "TrustServerCertificate must be false.");
    }

    private static bool HasNonRootPath(string origin)
    {
        var firstSlash = origin.IndexOf('/', "https://".Length);
        return firstSlash >= 0 && firstSlash != origin.Length - 1;
    }

    private static bool IsLocalHost(string host)
    {
        host = host.TrimEnd('.');
        return host.Length == 0 || host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || host.Equals(Environment.MachineName, StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)
            || IPAddress.TryParse(host, out var ip)
                && (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any)
                    || ip.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(ip.MapToIPv4()));
    }

    private static bool IsPrivateAddress(string host)
    {
        if (!IPAddress.TryParse(host, out var ip))
            return false;
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();
        var bytes = ip.GetAddressBytes();
        return bytes.Length == 16
            ? ip.IsIPv6LinkLocal || (bytes[0] & 0xFE) == 0xFC
            : bytes[0] == 10 || bytes[0] == 172 && bytes[1] is >= 16 and <= 31
                || bytes[0] == 192 && bytes[1] == 168 || bytes[0] == 169 && bytes[1] == 254;
    }

    private static T Read<T>(IConfiguration configuration, string section) where T : new()
    {
        try
        {
            return configuration.GetSection(section).Get<T>() ?? new T();
        }
        catch (InvalidOperationException)
        {
            // Configuration binder exceptions may include raw values in their inner exception.
            throw Invalid(section, "One or more settings have an invalid type.");
        }
    }

    private static InvalidOperationException Invalid(string key, string reason) =>
        new($"Invalid Production configuration '{key}'. {reason}");
}
