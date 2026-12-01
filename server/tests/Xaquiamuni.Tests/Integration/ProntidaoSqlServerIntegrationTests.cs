using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Api.Operacao;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Tests.Integration;

[Trait("Category", "SqlServerIntegration")]
public sealed class ProntidaoSqlServerIntegrationTests
{
    [SqlServerIntegrationFact]
    public async Task VerificaSqlEAzureSemEscreverERecuperaAposFalhaRemota()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
        var remotoDisponivel = false;
        var relogio = new Relogio();
        using var transporte = new ArmazenamentoAzureBlobImagemProdutoTests.Transporte((req, _) =>
        {
            Assert.Equal(HttpMethod.Get, req.Method);
            Assert.Equal("/photos", req.RequestUri!.AbsolutePath);
            Assert.Contains("restype=container", req.RequestUri.Query);
            return Task.FromResult(remotoDisponivel
                ? ArmazenamentoAzureBlobImagemProdutoTests.Propriedades("sintetico")
                : ArmazenamentoAzureBlobImagemProdutoTests.Erro(HttpStatusCode.ServiceUnavailable, "ServerBusy"));
        });
        var armazenamento = transporte.Criar();
        using var factory = CriarFactory(banco, relogio, armazenamento);
        using var client = ProntidaoTests.Cliente(factory);
        Assert.Same(relogio, factory.Services.GetRequiredService<TimeProvider>());
        Assert.Same(armazenamento, factory.Services.GetRequiredService<IArmazenamentoImagemProduto>());
        using var indisponivel = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, indisponivel.StatusCode);
        remotoDisponivel = true;
        await armazenamento.VerificarAcessoAsync(default);
        await using var db = banco.CreateVerificationContext();
        Assert.True(await new SondagemSql(db).VerificarAsync(default), "Sonda SQL falhou com o banco migrado.");
        relogio.Avancar();
        using var recuperado = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, recuperado.StatusCode);
        Assert.Equal("{\"status\":\"ready\"}", await recuperado.Content.ReadAsStringAsync());

        Assert.False(await db.Users.AnyAsync());
        Assert.False(await db.Pedidos.AnyAsync());
        Assert.False(await db.EmailOutboxMessages.AnyAsync());
        Assert.False(await db.ProdutoImagens.AnyAsync());
        await db.Database.ExecuteSqlRawAsync("EXEC sp_rename 'dbo.LimpezasImagensProdutos.UploadId', 'ColunaIncompativel', 'COLUMN'");
        relogio.Avancar();
        using var schema = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, schema.StatusCode);
    }

    [SqlServerIntegrationFact]
    public async Task MigrationsPendentesRetornam503MesmoComBancoAcessivel()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(targetMigration: "20261130035423_RegistrarEventosFinanceirosVendaExterna");
        using var factory = CriarFactory(banco, new Relogio());
        using var client = ProntidaoTests.Cliente(factory);
        using var resposta = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
        await using var db = banco.CreateVerificationContext();
        Assert.Single(await db.Database.GetPendingMigrationsAsync());
    }

    private static WebApplicationFactory<Program> CriarFactory(SqlServerTestDatabase banco, Relogio relogio,
        IArmazenamentoImagemProduto? armazenamento = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SqlServer"] = banco.ConexaoIsolada,
                    ["EmailOutboxWorker:Enabled"] = "false",
                    ["ExpiracaoPedidosWorker:Enabled"] = "false"
                }));
            builder.ConfigureTestServices(services =>
            {
                services.AddDbContext<XaquiamuniDbContext>(options => options.UseSqlServer(banco.ConexaoIsolada));
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(relogio);
                if (armazenamento is not null)
                {
                    services.RemoveAll<IArmazenamentoImagemProduto>();
                    services.AddSingleton(armazenamento);
                }
            });
        });

    private sealed class Relogio : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Interlocked.Read(ref _ticks);
        public void Avancar() => Interlocked.Add(ref _ticks, TimeSpan.FromSeconds(11).Ticks);
    }
}
