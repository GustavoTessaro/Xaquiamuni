using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xaquiamuni.Api.Operacao;

namespace Xaquiamuni.Tests;

public sealed class ProntidaoTests
{
    [Fact]
    public async Task LivenessIndependeDoSqlEReadinessOcultaFalha()
    {
        var falha = new FalhaSql();
        using var factory = CriarFactory(falha);
        using var client = Cliente(factory);
        foreach (var rota in new[] { "/health", "/health/live" })
        {
            using var resposta = await client.GetAsync(rota);
            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            Assert.Equal("{\"status\":\"healthy\"}", await resposta.Content.ReadAsStringAsync());
            Assert.True(resposta.Headers.CacheControl?.NoStore);
        }
        Assert.Equal(0, falha.Tentativas);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            using var resposta = await client.GetAsync("/health/ready");
            Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
            Assert.Equal("{\"status\":\"unavailable\"}", await resposta.Content.ReadAsStringAsync());
            Assert.True(resposta.Headers.CacheControl?.NoStore);
        }));
        Assert.Equal(1, falha.Tentativas);
    }

    [Fact]
    public async Task CancelarUmaEsperaNaoCancelaSondagemCompartilhadaQueTemPrazoProprio()
    {
        var falha = new FalhaSql(atrasar: true);
        using var factory = CriarFactory(falha);
        using var client = Cliente(factory);
        var prontidao = factory.Services.GetRequiredService<Prontidao>();
        using var cts = new CancellationTokenSource();
        var primeira = prontidao.VerificarAsync(cts.Token);
        await falha.Iniciou.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => primeira);
        using var resposta = await client.GetAsync("/health/ready").WaitAsync(TimeSpan.FromSeconds(6));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
        Assert.Equal(1, falha.Tentativas);
    }

    private static WebApplicationFactory<Program> CriarFactory(FalhaSql falha) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:SqlServer"] = "Server=example.invalid;Database=Synthetic;Integrated Security=True",
                    ["EmailOutboxWorker:Enabled"] = "false",
                    ["ExpiracaoPedidosWorker:Enabled"] = "false"
                }));
            builder.ConfigureTestServices(services =>
                services.AddSingleton<ISondagemSql>(falha));
        });

    internal static HttpClient Cliente(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private sealed class FalhaSql(bool atrasar = false) : ISondagemSql
    {
        public int Tentativas { get; private set; }
        public TaskCompletionSource Iniciou { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public async Task<bool> VerificarAsync(CancellationToken cancellationToken)
        {
            Tentativas++;
            Iniciou.TrySetResult();
            if (atrasar)
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("segredo-sintetico");
        }
    }
}
