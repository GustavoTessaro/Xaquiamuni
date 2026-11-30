using Microsoft.Extensions.DependencyInjection;

namespace Xaquiamuni.BootstrapAdmin;

internal static class Program
{
    private static Task<int> Main(string[] args) =>
        ConsoleBootstrap.ExecutarAsync(args, Console.Out, async (dryRun, ct) =>
        {
            var destino = DestinoBootstrap.Configurar(
                Environment.GetEnvironmentVariable("XAQUIAMUNI_BOOTSTRAP_AMBIENTE"),
                Environment.GetEnvironmentVariable("XAQUIAMUNI_BOOTSTRAP_SERVIDOR"),
                Environment.GetEnvironmentVariable("XAQUIAMUNI_BOOTSTRAP_BANCO"),
                Environment.GetEnvironmentVariable("XAQUIAMUNI_BOOTSTRAP_CONEXAO"));
            await using var provider = Provisionamento.Servicos(destino).BuildServiceProvider();
            await using var scope = provider.CreateAsyncScope();
            return await ConsoleBootstrap.OperarAsync(scope.ServiceProvider.GetRequiredService<Provisionamento>(),
                dryRun, Console.Out, Console.ReadLine, ConsoleBootstrap.LerSenha, ct);
        });
}
