using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Xaquiamuni.Aplicacao.Imagens;

namespace Xaquiamuni.Infraestrutura.Imagens;

public sealed class ArmazenamentoAzureBlobImagemProduto(BlobContainerClient container) : IArmazenamentoImagemProduto
{
    private const string MetadadoOperacao = "uploadoperation";
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(8);

    public async Task VerificarAcessoAsync(CancellationToken ct) =>
        _ = await ExecutarAsync(token => container.GetPropertiesAsync(cancellationToken: token), ct);

    public Task ArmazenarAsync(string chave, Stream conteudo, CancellationToken cancellationToken = default) =>
        ArmazenarAsync(chave, conteudo, Guid.NewGuid(), cancellationToken);

    internal async Task ArmazenarAsync(string chave, Stream conteudo, Guid operacao, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        var blob = Blob(chave);
        var dono = operacao.ToString("N");
        try
        {
            await ExecutarAsync(async token => await blob.UploadAsync(conteudo, new BlobUploadOptions
            {
                Conditions = new BlobRequestConditions { IfNoneMatch = ETag.All },
                HttpHeaders = new BlobHttpHeaders { ContentType = "image/webp" },
                Metadata = new Dictionary<string, string> { [MetadadoOperacao] = dono }
            }, token), ct);
        }
        catch (IOException erro) when (erro is FalhaBlob { PodeTerGravado: true })
        {
            // Um HEAD confirma a propriedade da tentativa mesmo se o PUT perdeu a resposta.
            var propriedades = await PropriedadesAsync(blob, ct);
            if (!PertenceA(propriedades, dono)) throw;
        }
    }

    public async Task<Stream?> AbrirLeituraAsync(string chave, CancellationToken cancellationToken = default)
    {
        var blob = Blob(chave);
        try
        {
            var resposta = await ExecutarAsync(token => blob.DownloadStreamingAsync(cancellationToken: token), cancellationToken);
            return resposta.Value.Content;
        }
        catch (FalhaBlob erro) when (erro.BlobAusente) { return null; }
    }

    public async Task<bool> ExisteAsync(string chave, CancellationToken cancellationToken = default) =>
        await PropriedadesAsync(Blob(chave), cancellationToken) is not null;

    public Task ExcluirAsync(string chave, CancellationToken cancellationToken = default) =>
        ExcluirAsync(Blob(chave), null, cancellationToken);

    internal async Task ExcluirSePertencerAsync(string chave, Guid operacao, CancellationToken ct)
    {
        var blob = Blob(chave);
        var propriedades = await PropriedadesAsync(blob, ct);
        if (PertenceA(propriedades, operacao.ToString("N")))
            await ExcluirAsync(blob, new BlobRequestConditions { IfMatch = propriedades!.ETag }, ct);
    }

    private static async Task ExcluirAsync(BlockBlobClient blob, BlobRequestConditions? condicoes, CancellationToken ct)
    {
        try { await ExecutarAsync(token => blob.DeleteAsync(conditions: condicoes, cancellationToken: token), ct); }
        catch (FalhaBlob erro) when (erro.BlobAusente) { }
    }

    private static async Task<BlobProperties?> PropriedadesAsync(BlockBlobClient blob, CancellationToken ct)
    {
        try { return (await ExecutarAsync(token => blob.GetPropertiesAsync(cancellationToken: token), ct)).Value; }
        catch (FalhaBlob erro) when (erro.BlobAusente) { return null; }
    }

    private static bool PertenceA(BlobProperties? propriedades, string operacao) =>
        propriedades is not null && propriedades.Metadata.TryGetValue(MetadadoOperacao, out var dono) && dono == operacao;

    private BlockBlobClient Blob(string chave) =>
        ChaveArmazenamentoImagemProduto.EhValida(chave)
            ? container.GetBlockBlobClient(chave.ToLowerInvariant())
            : throw new ArgumentException("A chave deve ser uma chave de imagem gerada pelo sistema.", nameof(chave));

    private static async Task<T> ExecutarAsync<T>(Func<CancellationToken, Task<T>> executar, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limite.CancelAfter(Limite);
        try { return await executar(limite.Token); }
        catch (AuthenticationFailedException) { throw new FalhaBlob("Falha de autenticação no armazenamento de imagens."); }
        catch (RequestFailedException erro) when (erro.Status is 401 or 403)
        {
            throw new FalhaBlob(erro.Status == 401 ? "Falha de autenticação no armazenamento de imagens."
                : "Acesso ao armazenamento de imagens negado.");
        }
        catch (RequestFailedException erro) when (BlobAusente(erro))
        { throw new FalhaBlob("Imagem ausente no armazenamento.", BlobAusente: true); }
        catch (RequestFailedException erro) when (erro.Status is 409 or 412)
        { throw new FalhaBlob("Conflito de gravação no armazenamento de imagens.", PodeTerGravado: true); }
        catch (RequestFailedException erro) when (erro.Status is 408 or 504 || erro.ErrorCode == "OperationTimedOut")
        { throw new FalhaBlob("Tempo limite excedido no armazenamento de imagens.", PodeTerGravado: true); }
        catch (RequestFailedException erro)
        {
            throw new FalhaBlob("Armazenamento de imagens indisponível.",
                PodeTerGravado: erro.Status is 0 or 429 or >= 500);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { throw new FalhaBlob("Tempo limite excedido no armazenamento de imagens.", PodeTerGravado: true); }
        catch (TimeoutException)
        { throw new FalhaBlob("Tempo limite excedido no armazenamento de imagens.", PodeTerGravado: true); }
        catch (Exception erro) when (erro is HttpRequestException or IOException)
        { throw new FalhaBlob("Falha de comunicação no armazenamento de imagens.", PodeTerGravado: true); }
    }

    private static bool BlobAusente(RequestFailedException erro) =>
        erro.Status == 404 && (erro.ErrorCode == "BlobNotFound"
            || (erro.GetRawResponse()?.Headers.TryGetValue("x-ms-error-code", out var codigo) == true
                && codigo == "BlobNotFound"));

    private sealed class FalhaBlob(string mensagem, bool BlobAusente = false, bool PodeTerGravado = false) : IOException(mensagem)
    {
        public bool BlobAusente { get; } = BlobAusente;
        public bool PodeTerGravado { get; } = PodeTerGravado;
    }
}
