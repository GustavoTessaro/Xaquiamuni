using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Infraestrutura.Imagens;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Api.Operacao;

internal sealed class Prontidao(IServiceScopeFactory escopos, TimeProvider relogio,
    IHostApplicationLifetime vida, ILogger<Prontidao> logger)
{
    private static readonly TimeSpan Cache = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan Limite = TimeSpan.FromSeconds(3);
    private readonly object _sync = new();
    private Task<bool>? _sondagem;
    private long _inicio;

    internal static void Mapear(WebApplication app) =>
        app.MapWhen(contexto => HttpMethods.IsGet(contexto.Request.Method)
                && contexto.Request.Path.StartsWithSegments("/health")
                && Caminho(contexto) is "/health" or "/health/live" or "/health/ready",
            ramo => ramo.Run(async contexto =>
            {
                contexto.Response.Headers.CacheControl = "no-store";
                var resultado = Caminho(contexto) == "/health/ready"
                    ? await ResponderAsync(contexto, contexto.RequestServices.GetRequiredService<Prontidao>())
                    : Results.Ok(new { status = "healthy" });
                await resultado.ExecuteAsync(contexto);
            }));

    private static string? Caminho(HttpContext contexto) =>
        contexto.Request.Path.Value?.TrimEnd('/').ToLowerInvariant();

    private static async Task<IResult> ResponderAsync(HttpContext contexto, Prontidao prontidao) =>
        await prontidao.VerificarAsync(contexto.RequestAborted)
            ? Results.Ok(new { status = "ready" })
            : Results.Json(new { status = "unavailable" }, statusCode: StatusCodes.Status503ServiceUnavailable);

    internal Task<bool> VerificarAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        lock (_sync)
        {
            if (_sondagem is null || _sondagem.IsCompleted && relogio.GetElapsedTime(_inicio) >= Cache)
            {
                _inicio = relogio.GetTimestamp();
                _sondagem = SondarAsync();
            }
            return _sondagem.WaitAsync(ct);
        }
    }

    private async Task<bool> SondarAsync()
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(vida.ApplicationStopping);
        limite.CancelAfter(Limite);
        var sql = ChecarAsync("sql", (servicos, ct) => servicos.GetRequiredService<ISondagemSql>().VerificarAsync(ct), limite.Token);
        var imagens = ChecarAsync("imagens", VerificarImagensAsync, limite.Token);
        try
        {
            var resultados = await Task.WhenAll(sql, imagens).WaitAsync(limite.Token);
            return resultados.All(ok => ok);
        }
        catch (OperationCanceledException)
        {
            if (!vida.ApplicationStopping.IsCancellationRequested)
                logger.LogWarning("Prontidão indisponível por tempo limite.");
            return false;
        }
    }

    private async Task<bool> ChecarAsync(string dependencia,
        Func<IServiceProvider, CancellationToken, Task<bool>> checar, CancellationToken ct)
    {
        try
        {
            await using var escopo = escopos.CreateAsyncScope();
            if (await checar(escopo.ServiceProvider, ct))
                return true;
            logger.LogWarning("Prontidão indisponível em {Dependencia} por schema incompatível.", dependencia);
        }
        catch (Exception erro)
        {
            if (!ct.IsCancellationRequested)
                logger.LogWarning("Prontidão indisponível em {Dependencia} ({Tipo}, {Codigo}).",
                    dependencia, erro.GetType().Name, erro is SqlException sql ? sql.Number : erro.HResult);
        }
        return false;
    }

    private static async Task<bool> VerificarImagensAsync(IServiceProvider servicos, CancellationToken ct)
    {
        if (servicos.GetRequiredService<IArmazenamentoImagemProduto>() is ArmazenamentoAzureBlobImagemProduto azure)
            await azure.VerificarAcessoAsync(ct);
        return true;
    }
}

internal interface ISondagemSql
{
    Task<bool> VerificarAsync(CancellationToken ct);
}

internal sealed class SondagemSql(XaquiamuniDbContext db) : ISondagemSql
{
    public async Task<bool> VerificarAsync(CancellationToken ct)
    {
        if (!db.Database.IsSqlServer())
            return false;
        var esperadas = db.Database.GetMigrations().ToArray();

        // ADO.NET mantém falhas desta sonda fora dos logs automáticos de consultas do EF.
        await using var conexao = new SqlConnection(db.Database.GetConnectionString());
        await conexao.OpenAsync(ct);
        await using var comando = conexao.CreateCommand();
        comando.CommandTimeout = 2;
        comando.CommandText = """
            IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NOT NULL
                AND OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NOT NULL
                AND OBJECT_ID(N'dbo.EmailOutbox', N'U') IS NOT NULL
                AND COL_LENGTH(N'dbo.LimpezasImagensProdutos', N'UploadId') IS NOT NULL
                AND OBJECT_ID(N'dbo.Pedidos', N'U') IS NOT NULL
                EXEC(N'SELECT [MigrationId] FROM [dbo].[__EFMigrationsHistory] ORDER BY [MigrationId]');
            """;
        await using var leitor = await comando.ExecuteReaderAsync(ct);
        if (leitor.FieldCount != 1 || esperadas.Length == 0)
            return false;
        foreach (var migration in esperadas)
        {
            if (!await leitor.ReadAsync(ct) || leitor.GetString(0) != migration)
                return false;
        }
        return !await leitor.ReadAsync(ct);
    }
}
