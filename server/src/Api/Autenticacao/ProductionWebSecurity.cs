using System.Net;
using Azure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace Xaquiamuni.Api.Autenticacao;

internal sealed record ProductionWebSecurity(
    string ApplicationName, Uri KeyRingBlobUri, Uri KeyVaultKeyUri, Guid? ManagedIdentityClientId,
    IPAddress[] Proxies, System.Net.IPNetwork[] Networks, int ForwardLimit)
{
    internal static ProductionWebSecurity Read(IConfiguration config)
    {
        var hosts = config["AllowedHosts"]?.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (hosts is not { Length: > 0 } || hosts.Any(host => Uri.CheckHostName(host) != UriHostNameType.Dns
            || !host.Contains('.') || host.Contains('*') || host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)))
            throw Invalid("AllowedHosts");

        // Reject the platform opt-in for a separate, unrestricted forwarded-headers middleware.
        if (IsEnabled(config["ForwardedHeaders_Enabled"]) || IsEnabled(config["ASPNETCORE_FORWARDEDHEADERS_ENABLED"]))
            throw Invalid("ASPNETCORE_FORWARDEDHEADERS_ENABLED");

        const string prefix = "ReverseProxy:";
        var proxies = config.GetSection(prefix + "KnownProxies").GetChildren()
            .Select(item => IPAddress.TryParse(item.Value, out var ip) && !ip.Equals(IPAddress.Any) && !ip.Equals(IPAddress.IPv6Any)
                ? ip : throw Invalid(prefix + "KnownProxies")).ToArray();
        var networks = config.GetSection(prefix + "KnownNetworks").GetChildren()
            .Select(item => System.Net.IPNetwork.TryParse(item.Value, out var network)
                && network.PrefixLength >= (network.BaseAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork ? 8 : 32)
                ? network : throw Invalid(prefix + "KnownNetworks")).ToArray();
        if (proxies.Length + networks.Length == 0)
            throw Invalid(prefix + "KnownProxies / KnownNetworks");
        var limit = 1;
        if (config[prefix + "ForwardLimit"] is { } rawLimit
            && (!int.TryParse(rawLimit, out limit) || limit is < 1 or > 5))
            throw Invalid(prefix + "ForwardLimit");

        const string dp = "DataProtection:";
        var name = config[dp + "ApplicationName"];
        if (string.IsNullOrWhiteSpace(name) || name.Length > 128
            || name.Any(character => !char.IsAsciiLetterOrDigit(character) && character is not ('-' or '_' or '.')))
            throw Invalid(dp + "ApplicationName");

        var blob = AzureUri(config, dp + "KeyRingBlobUri", ".blob.core.windows.net");
        if (PathParts(blob).Length != 2)
            throw Invalid(dp + "KeyRingBlobUri");
        var key = AzureUri(config, dp + "KeyVaultKeyUri", ".vault.azure.net");
        var keyPath = PathParts(key);
        if (keyPath.Length != 2 || keyPath[0] != "keys"
            || keyPath[1].Any(character => !char.IsAsciiLetterOrDigit(character) && character != '-'))
            throw Invalid(dp + "KeyVaultKeyUri");

        Guid? identity = null;
        if (config[dp + "ManagedIdentityClientId"] is { } rawIdentity)
        {
            if (!Guid.TryParseExact(rawIdentity, "D", out var id) || id == Guid.Empty)
                throw Invalid(dp + "ManagedIdentityClientId");
            identity = id;
        }

        return new(name, blob, key, identity, proxies, networks, limit);
    }

    internal void ConfigureForwarding(ForwardedHeadersOptions options)
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = ForwardLimit;
        options.KnownProxies.Clear();
        options.KnownIPNetworks.Clear();
        foreach (var proxy in Proxies)
            options.KnownProxies.Add(proxy);
        foreach (var network in Networks)
            options.KnownIPNetworks.Add(network);
    }

    internal void ConfigureKeyRing(IDataProtectionBuilder builder)
    {
        var identity = ManagedIdentityClientId is { } id
            ? ManagedIdentityId.FromUserAssignedClientId(id.ToString("D"))
            : ManagedIdentityId.SystemAssigned;
        var credential = new ManagedIdentityCredential(identity);
        builder.SetApplicationName(ApplicationName)
            .PersistKeysToAzureBlobStorage(KeyRingBlobUri, credential)
            .ProtectKeysWithAzureKeyVault(KeyVaultKeyUri, credential);
    }

    private static bool IsEnabled(string? value) =>
        value is "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    private static string[] PathParts(Uri uri) => uri.AbsolutePath[1..].Split('/');

    private static Uri AzureUri(IConfiguration config, string setting, string suffix)
    {
        var value = config[setting];
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || !uri.IsWellFormedOriginalString() || uri.Scheme != Uri.UriSchemeHttps
            || !uri.IsDefaultPort || uri.UserInfo.Length != 0 || value!.Contains('?') || value.Contains('#')
            || !uri.IdnHost.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
            || uri.IdnHost[..^suffix.Length].Contains('.')
            || PathParts(uri).Any(part => part.Length == 0 || part.Contains('%')))
            throw Invalid(setting);
        return uri;
    }

    private static InvalidOperationException Invalid(string setting) =>
        new($"Invalid Production configuration '{setting}'.");
}
