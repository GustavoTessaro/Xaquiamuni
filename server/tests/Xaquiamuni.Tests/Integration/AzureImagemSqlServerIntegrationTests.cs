using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Xaquiamuni.Aplicacao.Catalogo.Imagens;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Dominio.Entidades;
using Xaquiamuni.Infraestrutura.Imagens;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Tests.Integration;

[Trait("Category", "SqlServerIntegration")]
public sealed class AzureImagemSqlServerIntegrationTests
{
    [SqlServerIntegrationFact]
    public async Task SubstituicaoReverteSqlERecuperaBlobOrfaoPreservandoImagemCompartilhada()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync();
        var relogio = new Relogio();
        var blobs = new Dictionary<string, string>();
        var falharUpload = false;
        var pausarProximoPut = 0;
        var primeiroPut = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var liberarPut = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var transporte = new ArmazenamentoAzureBlobImagemProdutoTests.Transporte(async (req, ct) =>
        {
            var caminho = req.RequestUri!.AbsolutePath;
            if (req.Method == HttpMethod.Put)
            {
                if (falharUpload)
                    return ArmazenamentoAzureBlobImagemProdutoTests.Erro(HttpStatusCode.ServiceUnavailable, "ServerBusy");
                var dono = Assert.Single(req.Headers.GetValues("x-ms-meta-uploadoperation"));
                Assert.True(blobs.TryAdd(caminho, dono));
                if (Interlocked.Exchange(ref pausarProximoPut, 0) == 1)
                {
                    primeiroPut.SetResult();
                    await liberarPut.Task.WaitAsync(ct);
                }
                return new HttpResponseMessage(HttpStatusCode.Created);
            }
            if (!blobs.TryGetValue(caminho, out var operacao))
                return ArmazenamentoAzureBlobImagemProdutoTests.Erro(HttpStatusCode.NotFound, "BlobNotFound");
            if (req.Method == HttpMethod.Delete)
            {
                blobs.Remove(caminho);
                return new HttpResponseMessage(HttpStatusCode.Accepted);
            }
            return ArmazenamentoAzureBlobImagemProdutoTests.Propriedades(operacao);
        });
        var armazenamento = transporte.Criar();
        await using var inicio = banco.CreateVerificationContext();
        var categoria = Categoria.Criar("Imagens Azure", null, 0);
        var produto = Produto.CriarSimples("Primeiro", null, categoria, "UN", 10);
        var vizinho = Produto.CriarSimples("Segundo", null, categoria, "UN", 10);
        inicio.Produtos.AddRange(produto, vizinho);
        await inicio.SaveChangesAsync();
        var variante = Assert.Single(produto.Variantes);

        var entrada = new AdicionarImagemProdutoInput(
            new MemoryStream(AdminProdutoImagemSqlServerIntegrationTests.CreateSyntheticPng()), "original.png", [variante.Id]);
        using var original = entrada.Arquivo!;
        var criada = await Gerenciar(inicio).AdicionarAsync(produto.Id, entrada);
        Assert.Equal(ProdutoImagemOperacaoStatus.Success, criada.Status);
        var imagem = criada.Imagem!;
        var chave = await ChaveAtual();
        var alias = "product-images/" + chave.Split('/')[1][..^5].ToUpperInvariant() + ".webp";
        var compartilhada = vizinho.AdicionarImagem(alias, "compartilhada.webp", "image/webp", 3, 10, 10);
        inicio.ProdutoImagens.Add(compartilhada);
        await inicio.SaveChangesAsync();

        await using var novoProcesso = banco.CreateVerificationContext();
        using var leitura = await Gerenciar(novoProcesso).AbrirConteudoAsync(produto.Id, imagem.Id);
        Assert.NotNull(leitura.Conteudo);
        falharUpload = true;
        Assert.Equal(ProdutoImagemOperacaoStatus.StorageUnavailable, (await Substituir(novoProcesso)).Status);
        Assert.Equal(chave, await ChaveAtual());
        falharUpload = false;

        var options = new DbContextOptionsBuilder<XaquiamuniDbContext>().UseSqlServer(banco.ConexaoIsolada)
            .AddInterceptors(new FalhaAntesDoCommit()).Options;
        await using var falha = new XaquiamuniDbContext(options);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Substituir(falha));
        Assert.Equal(chave, await ChaveAtual());
        Assert.Equal(2, blobs.Count);

        relogio.Avancar(TimeSpan.FromMinutes(11));
        await Limpar();
        Assert.Single(blobs);
        Assert.True(await armazenamento.ExisteAsync(alias));

        var substituida = await Substituir(novoProcesso);
        Assert.Equal(ProdutoImagemOperacaoStatus.Success, substituida.Status);
        Assert.Equal(imagem.Id, substituida.Imagem!.Id);
        Assert.Equal(variante.Id, Assert.Single(substituida.Imagem.VarianteIds));
        Assert.NotEqual(chave, await ChaveAtual());
        await Limpar();
        Assert.Equal(2, blobs.Count);
        Assert.True(await armazenamento.ExisteAsync(alias));
        Assert.Equal(ProdutoImagemOperacaoStatus.CleanupPending,
            (await Gerenciar(novoProcesso).RemoverAsync(vizinho.Id, compartilhada.Id)).Status);
        relogio.Avancar(TimeSpan.FromMinutes(11));
        await Limpar();
        Assert.Single(blobs);
        Assert.False(await armazenamento.ExisteAsync(alias));
        Assert.True(await armazenamento.ExisteAsync(await ChaveAtual()));

        await using var contextoPrimeira = banco.CreateVerificationContext();
        await using var contextoSegunda = banco.CreateVerificationContext();
        Volatile.Write(ref pausarProximoPut, 1);
        var primeira = Substituir(contextoPrimeira);
        ProdutoImagemOperacaoResult resultadoPrimeira;
        try
        {
            await primeiroPut.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(ProdutoImagemOperacaoStatus.Success, (await Substituir(contextoSegunda)).Status);
        }
        finally
        {
            liberarPut.TrySetResult();
            resultadoPrimeira = await primeira;
        }
        Assert.Equal(ProdutoImagemOperacaoStatus.Conflict, resultadoPrimeira.Status);
        relogio.Avancar(TimeSpan.FromMinutes(11));
        await Limpar();
        Assert.Single(blobs);
        Assert.True(await armazenamento.ExisteAsync(await ChaveAtual()));

        GerenciarImagensProduto Gerenciar(XaquiamuniDbContext db) =>
            new(new EfProdutoRepository(db), new ProcessadorImagemProduto(), armazenamento,
                new ProdutoImagemOperacaoLogger(NullLogger<ProdutoImagemOperacaoLogger>.Instance),
                new PrepararUploadAzureImagemProduto(db, armazenamento, relogio));

        async Task<string> ChaveAtual() =>
            await inicio.ProdutoImagens.Where(i => i.Id == imagem.Id).Select(i => i.ChaveArmazenamento).SingleAsync();

        async Task<ProdutoImagemOperacaoResult> Substituir(XaquiamuniDbContext db)
        {
            using var conteudo = new MemoryStream(AdminProdutoImagemSqlServerIntegrationTests.CreateSyntheticPng());
            return await Gerenciar(db).SubstituirAsync(produto.Id, imagem.Id, new(conteudo, "nova.png"));
        }

        async Task Limpar()
        {
            await using var db = banco.CreateVerificationContext();
            await new LimpezaImagensProduto(db, armazenamento, relogio, NullLogger<LimpezaImagensProduto>.Instance)
                .ProcessarAsync(default);
        }
    }

    [SqlServerIntegrationFact]
    public async Task LimpezaEsperaUploadAtivoEReprocessaExclusaoComRespostaPerdida()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync();
        var relogio = new Relogio();
        string? dono = null;
        var exclusoes = 0;
        using var transporte = new ArmazenamentoAzureBlobImagemProdutoTests.Transporte((req, _) =>
        {
            if (req.Method == HttpMethod.Put)
            {
                dono = Assert.Single(req.Headers.GetValues("x-ms-meta-uploadoperation"));
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
            }
            if (req.Method == HttpMethod.Delete)
            {
                Assert.Equal("\"etag\"", Assert.Single(req.Headers.IfMatch).Tag);
                exclusoes++;
                dono = null;
                throw new HttpRequestException("Resposta perdida.");
            }

            Assert.Equal(HttpMethod.Head, req.Method);
            return Task.FromResult(dono is null
                ? ArmazenamentoAzureBlobImagemProdutoTests.Erro(HttpStatusCode.NotFound, "BlobNotFound")
                : ArmazenamentoAzureBlobImagemProdutoTests.Propriedades(dono));
        });
        var armazenamento = transporte.Criar();
        await using var escritor = banco.CreateVerificationContext();
        var preparador = new PrepararUploadAzureImagemProduto(escritor, armazenamento, relogio);
        var chave = ChaveArmazenamentoImagemProduto.Gerar();
        await using (var upload = await preparador.PrepararAsync(chave, default))
        {
            using var conteudo = new MemoryStream([1, 2, 3]);
            await upload.ArmazenarAsync(conteudo, default);
            relogio.Avancar(TimeSpan.FromMinutes(11));
            await ProcessarAsync();
            Assert.Equal(0, exclusoes);
            await using var transacao = await escritor.Database.BeginTransactionAsync();
            await upload.ConfirmarBloqueioAsync(default);
            await transacao.RollbackAsync();
        }

        await ProcessarAsync();
        Assert.Equal(1, exclusoes);
        Assert.Equal(1, await escritor.Set<LimpezaImagemProduto>().CountAsync());
        relogio.Avancar(TimeSpan.FromMinutes(2));
        await ProcessarAsync();
        Assert.Equal(1, exclusoes);
        Assert.False(await escritor.Set<LimpezaImagemProduto>().AnyAsync());

        async Task ProcessarAsync()
        {
            await using var contexto = banco.CreateVerificationContext();
            var worker = new LimpezaImagensProduto(contexto, armazenamento, relogio,
                NullLogger<LimpezaImagensProduto>.Instance);
            await worker.ProcessarAsync(default);
        }
    }

    [SqlServerIntegrationFact]
    public async Task FalhaPersistenteDeUmBlobNaoBloqueiaOutrasIntencoes()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync();
        var relogio = new Relogio();
        var bloqueada = ChaveArmazenamentoImagemProduto.Gerar();
        var livre = ChaveArmazenamentoImagemProduto.Gerar();
        var chamadasBloqueadas = 0;
        var chamadasLivres = 0;
        using var transporte = new ArmazenamentoAzureBlobImagemProdutoTests.Transporte((req, _) =>
        {
            Assert.Equal(HttpMethod.Delete, req.Method);
            if (req.RequestUri!.AbsolutePath.EndsWith(bloqueada, StringComparison.Ordinal))
            {
                chamadasBloqueadas++;
                return Task.FromResult(ArmazenamentoAzureBlobImagemProdutoTests.Erro(HttpStatusCode.Forbidden, "AuthorizationFailure"));
            }
            Assert.EndsWith(livre, req.RequestUri.AbsolutePath, StringComparison.Ordinal);
            chamadasLivres++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Accepted));
        });
        var armazenamento = transporte.Criar();
        await using var db = banco.CreateVerificationContext();
        var agora = relogio.GetUtcNow();
        db.Add(new LimpezaImagemProduto(Guid.NewGuid(), bloqueada, agora.AddSeconds(-2)));
        db.Add(new LimpezaImagemProduto(Guid.NewGuid(), livre, agora.AddSeconds(-1)));
        await db.SaveChangesAsync();
        await Processar();
        Assert.Equal(bloqueada, (await db.Set<LimpezaImagemProduto>().AsNoTracking().SingleAsync()).Chave);
        relogio.Avancar(TimeSpan.FromMinutes(2));
        await Processar();
        Assert.Equal(1, chamadasLivres);
        Assert.Equal(2, chamadasBloqueadas);
        Assert.Equal(1, await db.Set<LimpezaImagemProduto>().CountAsync());

        async Task Processar()
        {
            await using var contexto = banco.CreateVerificationContext();
            await new LimpezaImagensProduto(contexto, armazenamento, relogio, NullLogger<LimpezaImagensProduto>.Instance)
                .ProcessarAsync(default);
        }
    }

    private sealed class Relogio : TimeProvider
    {
        private DateTimeOffset agora = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => agora;
        public void Avancar(TimeSpan intervalo) => agora += intervalo;
    }

    private sealed class FalhaAntesDoCommit : SaveChangesInterceptor
    {
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Falha SQL simulada antes do commit.");
    }
}
