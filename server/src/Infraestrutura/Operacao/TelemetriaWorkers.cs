using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Xaquiamuni.Infraestrutura.Operacao;

internal static class TelemetriaWorkers
{
    private static readonly Meter Meter = new("Xaquiamuni.Workers");
    private static readonly Counter<long> Ciclos = Meter.CreateCounter<long>("xaquiamuni.worker.cycles");
    private static readonly Histogram<double> Duracao = Meter.CreateHistogram<double>("xaquiamuni.worker.cycle.duration", "ms");
    private static readonly Counter<long> Itens = Meter.CreateCounter<long>("xaquiamuni.worker.items");

    internal static void RegistrarCiclo(string worker, long inicio, string resultado)
    {
        var tags = new TagList { { "worker", worker }, { "result", resultado } };
        Ciclos.Add(1, tags);
        Duracao.Record(Stopwatch.GetElapsedTime(inicio).TotalMilliseconds, tags);
    }

    internal static void RegistrarItens(string worker, string resultado, int quantidade = 1)
    {
        if (quantidade > 0)
            Itens.Add(quantidade, new TagList { { "worker", worker }, { "result", resultado } });
    }
}
