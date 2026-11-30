using Microsoft.EntityFrameworkCore;
using Xaquiamuni.Aplicacao.Estoque;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Infraestrutura.Persistencia;

public sealed partial class EfEstoqueProdutoAcabadoRepository
{
    public async Task<PaginaDevolucoesPendentes> ListarDevolucoesPendentesAsync(int pagina, CancellationToken ct)
    {
        const int tamanho = 20;
        var linhas = await _dbContext.Set<VendaExterna>().AsNoTracking()
            .Select(v => new
            {
                v.Id, v.Comprador, v.ObrigacaoDesdeUtc,
                Valor = v.Recebimentos.Where(r => !v.Correcoes.Any(c => c.RecebimentoId == r.Id)).Sum(r => r.ValorCentavos)
                    - v.Devolucoes.Sum(d => d.ValorCentavos)
                    - (v.Situacao == SituacaoVendaExterna.Cancelada ? 0 : v.TotalCentavos),
            })
            .Where(v => v.Valor > 0).OrderBy(v => v.ObrigacaoDesdeUtc).ThenBy(v => v.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho + 1).ToListAsync(ct);
        return new(linhas.Take(tamanho).Select(v => new PendenciaDevolucaoVendaExterna(
            v.Id, v.Comprador, v.Valor.ToString(), v.ObrigacaoDesdeUtc)).ToArray(), linhas.Count > tamanho);
    }

    public Task<VendaExternaResultado> CorrigirRecebimentoAsync(Guid id, Guid recebimento, CorrigirRecebimentoExternoInput input,
        Guid autor, Guid chave, Guid versao, CancellationToken ct) =>
        ExecutarVendaAsync(id, "corrigir-rec", new { recebimento, input }, autor, chave, async (venda, agora, _) =>
        {
            var motivo = MotivoFinanceiro(input.Motivo, input.Confirmado);
            var original = venda!.Recebimentos.FirstOrDefault(r => r.Id == recebimento);
            if (original is null || venda.Correcoes.Any(c => c.RecebimentoId == recebimento))
                throw new InvalidOperationException("O recebimento não está mais vigente.");
            var hoje = _calendario.ObterDataEm(agora);
            if (input.Data > hoje) throw new ArgumentException("Informe uma data efetiva de recebimento.");
            if (original.Data != input.Data && (original.Data.Year != hoje.Year || original.Data.Month != hoje.Month
                || input.Data.Year != hoje.Year || input.Data.Month != hoje.Month) && !input.ConfirmaPeriodo)
                throw new ArgumentException("Confirme a alteração nos períodos do financeiro.");
            var meio = LerEnum<MeioRecebimentoVendaExterna>(input.Meio);
            if (original.ValorCentavos == input.ValorCentavos && original.Data == input.Data && original.Meio == meio)
                return venda;
            await AplicarCorrecaoRecebimentoAsync(venda, recebimento, input.ValorCentavos, input.Data, meio, motivo,
                autor, chave, agora, ct);
            return venda;
        }, ct, versao);

    public Task<VendaExternaResultado> InvalidarRecebimentoAsync(Guid id, Guid recebimento, InvalidarRecebimentoExternoInput input,
        Guid autor, Guid chave, Guid versao, CancellationToken ct) =>
        ExecutarVendaAsync(id, "invalidar", new { recebimento, input }, autor, chave, async (venda, agora, _) =>
        {
            var motivo = MotivoFinanceiro(input.Motivo, input.Confirmado);
            await AplicarCorrecaoRecebimentoAsync(venda!, recebimento, null, default, default, motivo, autor, chave, agora, ct);
            return venda!;
        }, ct, versao);

    private async Task AplicarCorrecaoRecebimentoAsync(VendaExterna venda, Guid recebimento, long? valor, DateOnly data,
        MeioRecebimentoVendaExterna meio, string motivo, Guid autor, Guid chave, DateTimeOffset agora, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var antes = Capturar(venda);
        var versao = venda.Versao;
        var correcao = venda.CorrigirRecebimento(recebimento, valor, data, meio, autor, chave, agora, id);
        if (correcao.SubstitutoId is { } substituto)
            _dbContext.Add(venda.Recebimentos.Single(r => r.Id == substituto));
        _dbContext.Add(correcao);
        await RegistrarRevisaoAsync(venda, versao, valor.HasValue ? "CorrecaoRecebimento" : "InvalidacaoRecebimento",
            motivo, autor, agora, antes, ct, id);
    }

    public Task<VendaExternaResultado> DevolverAsync(Guid id, DevolverVendaExternaInput input, Guid autor, Guid chave,
        Guid versao, CancellationToken ct) =>
        ExecutarVendaAsync(id, "devolver", input, autor, chave, async (venda, agora, _) =>
        {
            var motivo = MotivoFinanceiro(input.Motivo, input.Confirmado);
            if (input.Data > _calendario.ObterDataEm(agora) || input.Referencia?.Any(char.IsControl) == true ||
                (venda!.ObrigacaoDesdeUtc is { } desde && input.Data < _calendario.ObterDataEm(desde)))
                throw new ArgumentException("Confira a data efetiva e a referência da devolução.");
            var revisao = Guid.NewGuid();
            var antes = Capturar(venda);
            var anterior = venda.Versao;
            _dbContext.Add(venda.Devolver(input.ValorCentavos, input.Data, LerEnum<MeioRecebimentoVendaExterna>(input.Meio),
                input.RecebimentoId, input.Referencia, revisao));
            await RegistrarRevisaoAsync(venda, anterior, "Devolucao", motivo, autor, agora, antes, ct, revisao);
            return venda;
        }, ct, versao);

    private static string MotivoFinanceiro(string? valor, bool confirmado)
    {
        var motivo = valor?.Trim();
        if (!confirmado || string.IsNullOrEmpty(motivo) || motivo.Length > 500 || motivo.Any(char.IsControl))
            throw new ArgumentException("Informe um motivo válido e confirme a operação.");
        return motivo;
    }

    private static RecebimentoVendaExternaDetalhe[] DetalharRecebimentos(VendaExterna venda) =>
        venda.Recebimentos.OrderBy(r => r.RegistradoEmUtc).ThenBy(r => r.Id)
            .Select(r =>
            {
                var correcao = venda.Correcoes.SingleOrDefault(c => c.RecebimentoId == r.Id);
                return new RecebimentoVendaExternaDetalhe(r.Id, r.Data, r.Meio.ToString(), r.ValorCentavos,
                    r.ResponsavelId, r.RegistradoEmUtc)
                {
                    Invalidado = correcao is not null, SubstitutoId = correcao?.SubstitutoId,
                    VinculadoADevolucao = venda.Devolucoes.Any(d => d.RecebimentoId == r.Id),
                };
            }).ToArray();

    private static DevolucaoVendaExternaDto[] DetalharDevolucoes(VendaExterna venda) =>
        venda.Devolucoes.OrderBy(d => d.Data).ThenBy(d => d.Id)
            .Select(d => new DevolucaoVendaExternaDto(d.Id, d.Data, d.Meio.ToString(), d.ValorCentavos.ToString(),
                d.RecebimentoId, d.Referencia)).ToArray();
}
