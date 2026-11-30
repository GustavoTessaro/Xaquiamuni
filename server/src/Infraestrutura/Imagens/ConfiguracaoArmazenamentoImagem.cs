using Azure.Core;
using Azure.Core.Pipeline;
using Azure.Identity;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;

namespace Xaquiamuni.Infraestrutura.Imagens;

internal sealed record ConfiguracaoArmazenamentoImagem(Uri Container, Guid? ClientId)
{
    private const string Prefixo = ArmazenamentoLocalImagemProdutoOptions.SectionName + ":";

    internal static ConfiguracaoArmazenamentoImagem? Ler(IConfiguration config, bool producao)
    {
        var provedor = config[Prefixo + "Provider"];
        if (!producao && provedor is null or "Local") return null;
        if (provedor != "AzureBlob") throw Invalida("Provider");

        var valor = config[Prefixo + "ContainerUri"];
        if (!Uri.TryCreate(valor, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps || uri.IsLoopback || uri.HostNameType != UriHostNameType.Dns
            || !uri.Host.Contains('.') || uri.Host.EndsWith(".localhost", StringComparison.OrdinalIgnoreCase)
            || uri.UserInfo.Length != 0 || valor.Contains('?') || valor.Contains('#')
            || valor.Contains('%') || valor.Contains('\\') || valor.Any(char.IsWhiteSpace))
            throw Invalida("ContainerUri");
        var nome = uri.AbsolutePath.Trim('/');
        if (nome.Length is < 3 or > 63 || !char.IsAsciiLetterOrDigit(nome[0]) || !char.IsAsciiLetterOrDigit(nome[^1])
            || nome.Contains("--") || nome.Any(c => !char.IsAsciiLetterLower(c) && !char.IsAsciiDigit(c) && c != '-')
            || !valor.EndsWith("/" + nome, StringComparison.Ordinal) && !valor.EndsWith("/" + nome + "/", StringComparison.Ordinal)
            || uri.AbsolutePath != "/" + nome && uri.AbsolutePath != "/" + nome + "/")
            throw Invalida("ContainerUri");
        var inicioCaminho = valor.IndexOf('/', "https://".Length);
        if (inicioCaminho < 0 || valor[inicioCaminho..] != uri.AbsolutePath)
            throw Invalida("ContainerUri");
        if (Uri.TryCreate(config["DataProtection:KeyRingBlobUri"], UriKind.Absolute, out var keyRing)
            && string.Equals(keyRing.Segments.ElementAtOrDefault(1)?.TrimEnd('/'), nome, StringComparison.OrdinalIgnoreCase))
            throw Invalida("ContainerUri (deve ser distinto do contêiner de Data Protection)");
        Guid? client = null;
        if (config[Prefixo + "ManagedIdentityClientId"] is { } clientId)
        {
            if (!Guid.TryParseExact(clientId, "D", out var id) || id == Guid.Empty)
                throw Invalida("ManagedIdentityClientId");
            client = id;
        }
        return new(uri, client);
    }

    internal BlobContainerClient CriarCliente()
    {
        var identidade = ClientId is { } id
            ? ManagedIdentityId.FromUserAssignedClientId(id.ToString("D"))
            : ManagedIdentityId.SystemAssigned;
        return new BlobContainerClient(Container, new ManagedIdentityCredential(identidade), CriarOpcoes());
    }

    internal static BlobClientOptions CriarOpcoes()
    {
        var opcoes = new BlobClientOptions
        {
            Retry = { MaxRetries = 0, NetworkTimeout = TimeSpan.FromSeconds(8) },
            Diagnostics = { IsLoggingEnabled = false }
        };
        opcoes.AddPolicy(new LimiteNoServico(), HttpPipelinePosition.PerCall);
        return opcoes;
    }

    private sealed class LimiteNoServico : HttpPipelineSynchronousPolicy
    {
        public override void OnSendingRequest(HttpMessage message)
        {
            // Limita a janela de conclusão no serviço mesmo quando o PUT perde a conexão.
            message.Request.Uri.AppendQuery("timeout", "8");
        }
    }

    private static InvalidOperationException Invalida(string chave) =>
        new($"Configuração de imagens ausente ou inválida: {Prefixo}{chave}.");
}
