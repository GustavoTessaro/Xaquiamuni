using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Infraestrutura.Imagens;

internal sealed class PrepararUploadAzureImagemProduto(
    XaquiamuniDbContext db, ArmazenamentoAzureBlobImagemProduto armazenamento, TimeProvider relogio)
    : IPrepararUploadImagemProduto
{
    internal static string Recurso(string chave) => "product-image:" + chave.ToLowerInvariant();

    public async Task<IUploadImagemProduto> PrepararAsync(string chave, CancellationToken ct)
    {
        if (!ChaveArmazenamentoImagemProduto.EhValida(chave))
            throw new ArgumentException("Chave de imagem inválida.", nameof(chave));

        var original = db.Database.GetConnectionString()!;
        // Uma conexão física exclusiva mantém o lock mesmo entre transações e o libera ao fechar.
        db.Database.SetConnectionString(new SqlConnectionStringBuilder(original) { Pooling = false }.ConnectionString);
        try
        {
            await db.Database.OpenConnectionAsync(ct);
            var recurso = Recurso(chave);
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @resultado int;
                EXEC @resultado = sys.sp_getapplock @Resource = {recurso},
                    @LockMode = 'Exclusive', @LockOwner = 'Session', @LockTimeout = 0;
                IF @resultado < 0 THROW 51000, 'Image upload lock unavailable.', 1;
                """, ct);
            var id = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [LimpezasImagensProdutos] ([Id], [Chave], [ProximaTentativaUtc], [UploadId])
                VALUES ({id}, {chave}, {relogio.GetUtcNow().AddMinutes(10)}, {id})
                """, ct);
            return new Upload(db, armazenamento, chave, id, original);
        }
        catch (Exception erro)
        {
            await FecharAsync(db, original);
            if (erro is SqlException) throw new IOException("Não foi possível registrar a intenção de upload de imagem.");
            throw;
        }
    }

    private static async ValueTask FecharAsync(XaquiamuniDbContext db, string original)
    {
        await db.Database.CloseConnectionAsync();
        db.Database.SetConnectionString(original);
    }

    private sealed class Upload(XaquiamuniDbContext db, ArmazenamentoAzureBlobImagemProduto armazenamento,
        string chave, Guid id, string original) : IUploadImagemProduto
    {
        public Task ArmazenarAsync(Stream conteudo, CancellationToken ct) =>
            armazenamento.ArmazenarAsync(chave, conteudo, id, ct);

        public Task ConfirmarBloqueioAsync(CancellationToken ct) =>
            db.Database.ExecuteSqlInterpolatedAsync($"""
                IF APPLOCK_MODE('public', {Recurso(chave)}, 'Session') <> 'Exclusive'
                    THROW 51000, 'Image upload lock lost.', 1;
                """, ct);

        public ValueTask DisposeAsync() => FecharAsync(db, original);
    }
}
