using System.Net;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Infraestrutura;
using Xaquiamuni.Infraestrutura.Imagens;

namespace Xaquiamuni.Tests;

public sealed class ArmazenamentoAzureBlobImagemProdutoTests
{
    [Theory]
    [InlineData("Provider", null)]
    [InlineData("Provider", "Local")]
    [InlineData("Provider", "synthetic-secret")]
    [InlineData("ContainerUri", "http://images.example.test/photos")]
    [InlineData("ContainerUri", "https://localhost/photos")]
    [InlineData("ContainerUri", "https://images.example.test")]
    [InlineData("ContainerUri", "https://images.example.test/a/../photos")]
    [InlineData("ContainerUri", "https://images.example.test/photos/subdir")]
    [InlineData("ContainerUri", "https://images.example.test/photos?sig=synthetic-secret")]
    [InlineData("ContainerUri", "https://images.example.test/photos#synthetic-secret")]
    [InlineData("ContainerUri", "https://user:synthetic-secret@images.example.test/photos")]
    [InlineData("ContainerUri", "https://images.example.test/keyring")]
    [InlineData("ManagedIdentityClientId", "synthetic-secret")]
    public void ProductionRejeitaConfiguracaoInseguraSemExporValor(string chave, string? valor)
    {
        var config = Configuracao();
        config["ProductImages:Storage:" + chave] = valor;
        var erro = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddInfrastructureServices(config, production: true));
        Assert.Contains("ProductImages:Storage:" + chave, erro.Message);
        Assert.DoesNotContain("synthetic-secret", erro.Message);
    }

    [Fact]
    public void ProductionRegistraAzureEPadraoLocalIndependeDaNuvem()
    {
        var config = Configuracao();
        config["ProductImages:Storage:ManagedIdentityClientId"] = Guid.NewGuid().ToString("D");
        Assert.NotNull(ConfiguracaoArmazenamentoImagem.Ler(config, true)!.ClientId);
        using var azure = new ServiceCollection().AddInfrastructureServices(config, true).BuildServiceProvider();
        Assert.IsType<ArmazenamentoAzureBlobImagemProduto>(azure.GetRequiredService<IArmazenamentoImagemProduto>());
        var locais = new ConfigurationBuilder().Build();
        var services = new ServiceCollection().AddInfrastructureServices(locais);
        Assert.Contains(services, s => s.ServiceType == typeof(IArmazenamentoImagemProduto)
            && s.ImplementationType == typeof(ArmazenamentoLocalImagemProduto));
        Assert.Null(ConfiguracaoArmazenamentoImagem.Ler(locais, false));
    }

    [Fact]
    public async Task PutCondicionalRecuperaRespostaPerdidaSemSobrescreverOutroUpload()
    {
        var chave = ChaveArmazenamentoImagemProduto.Gerar();
        string? dono = null;
        var puts = 0;
        using var http = new Transporte(async (req, ct) =>
        {
            Assert.Equal("/photos/" + chave, req.RequestUri!.AbsolutePath);
            Assert.Equal("?timeout=8", req.RequestUri.Query);
            if (req.Method == HttpMethod.Put)
            {
                Assert.Equal("*", Assert.Single(req.Headers.IfNoneMatch).Tag);
                Assert.Equal("image/webp", Assert.Single(req.Headers.GetValues("x-ms-blob-content-type")));
                Assert.Equal(new byte[] { 1, 2, 3 }, await req.Content!.ReadAsByteArrayAsync(ct));
                if (++puts > 1) return Erro(HttpStatusCode.PreconditionFailed, "ConditionNotMet");
                dono = Assert.Single(req.Headers.GetValues("x-ms-meta-uploadoperation"));
                throw new HttpRequestException("synthetic-secret");
            }
            Assert.Equal(HttpMethod.Head, req.Method);
            return Propriedades(dono!);
        });
        var provider = http.Criar();
        using var dados = new MemoryStream([1, 2, 3]);
        await provider.ArmazenarAsync(chave, dados);
        dados.Position = 0;
        var erro = await Assert.ThrowsAnyAsync<IOException>(() => provider.ArmazenarAsync(chave, dados));
        Assert.DoesNotContain("synthetic-secret", erro.ToString());
        Assert.Equal(2, puts);
        await Assert.ThrowsAsync<ArgumentException>(() => provider.AbrirLeituraAsync("../other/photos.webp"));
    }

    [Fact]
    public async Task LeStreamEExcluiComIdempotenciaDepoisDePerderResposta()
    {
        var excluido = false;
        var chave = ChaveArmazenamentoImagemProduto.Gerar();
        using var http = new Transporte((req, _) =>
        {
            if (excluido) return Task.FromResult(Erro(HttpStatusCode.NotFound, "BlobNotFound"));
            if (req.Method == HttpMethod.Delete)
            {
                excluido = true;
                throw new HttpRequestException("synthetic-secret");
            }
            return Task.FromResult(Propriedades("dono"));
        });
        var provider = http.Criar();
        await using var stream = await provider.AbrirLeituraAsync(chave);
        Assert.Equal(1, stream!.ReadByte());
        await Assert.ThrowsAnyAsync<IOException>(() => provider.ExcluirAsync(chave));
        await provider.ExcluirAsync(chave);
        Assert.Null(await provider.AbrirLeituraAsync(chave));
    }

    [Theory]
    [InlineData(401, "AuthenticationFailed", "autenticação")]
    [InlineData(403, "AuthorizationFailure", "negado")]
    [InlineData(404, "ContainerNotFound", "indisponível")]
    [InlineData(503, "ServerBusy", "indisponível")]
    public async Task FalhasRemotasNaoSaoAusenciaNemExibemDetalhes(int status, string codigo, string mensagem)
    {
        using var http = new Transporte((_, _) => Task.FromResult(Erro((HttpStatusCode)status, codigo)));
        var erro = await Assert.ThrowsAnyAsync<IOException>(() => http.Criar().AbrirLeituraAsync(ChaveArmazenamentoImagemProduto.Gerar()));
        Assert.Contains(mensagem, erro.Message);
        Assert.DoesNotContain("synthetic-secret", erro.ToString());
    }

    [Fact]
    public async Task TimeoutEDesistenciaDoChamadorSaoDistintos()
    {
        using var http = new Transporte((_, _) => throw new TimeoutException("synthetic-secret"));
        var provider = http.Criar();
        var chave = ChaveArmazenamentoImagemProduto.Gerar();
        var erro = await Assert.ThrowsAnyAsync<IOException>(() => provider.AbrirLeituraAsync(chave));
        Assert.Contains("Tempo limite", erro.Message);
        Assert.DoesNotContain("synthetic-secret", erro.ToString());
        using var remoto = new Transporte((_, _) => Task.FromResult(Erro(HttpStatusCode.GatewayTimeout, "OperationTimedOut")));
        var erroRemoto = await Assert.ThrowsAnyAsync<IOException>(() => remoto.Criar().AbrirLeituraAsync(chave));
        Assert.Contains("Tempo limite", erroRemoto.Message);
        Assert.DoesNotContain("synthetic-secret", erroRemoto.ToString());
        using var cancelamento = new CancellationTokenSource();
        cancelamento.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => provider.AbrirLeituraAsync(chave, cancelamento.Token));
    }

    private static IConfiguration Configuracao() => new ConfigurationBuilder().AddInMemoryCollection(
        new Dictionary<string, string?>
        {
            ["ProductImages:Storage:Provider"] = "AzureBlob",
            ["ProductImages:Storage:ContainerUri"] = "https://images.example.test/photos",
            ["DataProtection:KeyRingBlobUri"] = "https://storage.example.test/keyring/keys.xml"
        }).Build();

    internal static HttpResponseMessage Propriedades(string dono)
    {
        var resposta = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) };
        resposta.Headers.TryAddWithoutValidation("ETag", "\"etag\"");
        resposta.Headers.TryAddWithoutValidation("x-ms-meta-uploadoperation", dono);
        resposta.Content.Headers.ContentType = new("image/webp");
        resposta.Content.Headers.LastModified = DateTimeOffset.UnixEpoch;
        return resposta;
    }

    internal static HttpResponseMessage Erro(HttpStatusCode status, string codigo)
    {
        var resposta = new HttpResponseMessage(status)
        {
            Content = new StringContent($"<Error><Code>{codigo}</Code><Message>synthetic-secret</Message></Error>",
                System.Text.Encoding.UTF8, "application/xml")
        };
        resposta.Headers.TryAddWithoutValidation("x-ms-error-code", codigo);
        return resposta;
    }

    internal sealed class Transporte(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> enviar) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) => enviar(request, ct);

        internal ArmazenamentoAzureBlobImagemProduto Criar()
        {
            var opcoes = ConfiguracaoArmazenamentoImagem.CriarOpcoes();
            opcoes.Transport = new HttpClientTransport(this);
            return new(new BlobContainerClient(new Uri("https://images.example.test/photos"), opcoes));
        }
    }
}
