using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Infraestrutura.Imagens;

internal sealed record LimpezaImagemProduto(Guid Id, string Chave, DateTimeOffset ProximaTentativaUtc, Guid? UploadId = null);

public sealed class LimpezaImagensProduto(
    XaquiamuniDbContext db, IArmazenamentoImagemProduto armazenamento, TimeProvider relogio,
    ILogger<LimpezaImagensProduto> logger)
{
    public async Task ProcessarAsync(CancellationToken ct)
    {
        if (!db.Database.IsSqlServer()) return;
        var agora = relogio.GetUtcNow();
        var candidatos = await db.Set<LimpezaImagemProduto>().AsNoTracking()
            .Where(p => p.ProximaTentativaUtc <= agora)
            .OrderBy(p => p.ProximaTentativaUtc).ThenBy(p => p.Id)
            .Select(p => new { p.Id, p.Chave }).Take(32).ToArrayAsync(ct);
        foreach (var candidato in candidatos)
            await ProcessarAsync(candidato.Id, candidato.Chave, ct);
    }

    private async Task ProcessarAsync(Guid id, string chaveCandidata, CancellationToken ct)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (armazenamento is ArmazenamentoAzureBlobImagemProduto)
        {
            var recurso = PrepararUploadAzureImagemProduto.Recurso(chaveCandidata);
            var bloqueio = await db.Database.SqlQuery<int>($"""
                DECLARE @resultado int;
                EXEC @resultado = sys.sp_getapplock @Resource = {recurso},
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 0;
                SELECT @resultado AS [Value];
                """).ToListAsync(ct);
            if (bloqueio.Single() < 0) return;
        }
        var pendente = await db.Set<LimpezaImagemProduto>().FromSqlInterpolated($"""
            SELECT * FROM [LimpezasImagensProdutos] WITH (UPDLOCK)
            WHERE [Id] = {id} AND [ProximaTentativaUtc] <= {relogio.GetUtcNow()}
            """).SingleOrDefaultAsync(ct);
        if (pendente is null) return;

        var chave = pendente.Chave;
        logger.LogDebug("Processando intenção de limpeza de imagem {LimpezaId}.", id);
        var resultado = "arquivo excluído";
        if (!ChaveArmazenamentoImagemProduto.EhValida(chave))
        {
            logger.LogWarning("A intenção de limpeza {LimpezaId} contém chave inválida.", id);
            resultado = "chave inválida";
        }
        else if (await db.ProdutoImagens.AnyAsync(i =>
            EF.Functions.Collate(i.ChaveArmazenamento, "Latin1_General_100_CI_AS") == chave, ct))
        {
            resultado = "arquivo preservado por referência";
        }
        else
        {
            try
            {
                // A transação serializável protege a verificação de referências durante a exclusão limitada.
                if (pendente.UploadId is { } upload)
                {
                    if (armazenamento is not ArmazenamentoAzureBlobImagemProduto azure)
                        throw new IOException("A intenção de upload exige o provedor Azure Blob.");
                    await azure.ExcluirSePertencerAsync(chave, upload, ct);
                }
                else if (armazenamento is ArmazenamentoAzureBlobImagemProduto || await armazenamento.ExisteAsync(chave, ct))
                    await armazenamento.ExcluirAsync(chave, ct);
                else
                    resultado = "arquivo já ausente";
            }
            catch (Exception erro) when (erro is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning("A limpeza {LimpezaId} falhou no armazenamento ({TipoErro}, código {Codigo}) e será tentada novamente.",
                    id, erro.GetType().Name, erro.HResult);
                db.Entry(pendente).Property(p => p.ProximaTentativaUtc).CurrentValue = relogio.GetUtcNow().AddMinutes(1);
                await db.SaveChangesAsync(ct);
                await transacao.CommitAsync(ct);
                return;
            }
        }

        db.Remove(pendente);
        await db.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);
        logger.LogInformation("Limpeza de imagem {LimpezaId} concluída com resultado {Resultado}.", id, resultado);
    }
}

internal sealed class LimpezaImagensProdutoBackgroundService(
    IServiceScopeFactory escopos, ILogger<LimpezaImagensProdutoBackgroundService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var escopo = escopos.CreateAsyncScope();
                await escopo.ServiceProvider.GetRequiredService<LimpezaImagensProduto>().ProcessarAsync(stoppingToken);
            }
            catch (Exception erro) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(erro, "O processamento das limpezas de imagens será retomado na próxima execução.");
            }
        }
    }
}
