using Microsoft.EntityFrameworkCore;
using Xaquiamuni.Aplicacao.Estoque;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Infraestrutura.Persistencia;

public sealed partial class EfEstoqueProdutoAcabadoRepository
{
    private async Task<VendaExterna> CorrigirConjuntoAsync(VendaExterna venda, CorrigirVendaExternaInput input,
        string motivo, Guid autor, DateTimeOffset agora, byte[] fingerprint, CancellationToken ct)
    {
        var vigentes = venda.Itens.Where(i => i.Vigente).ToDictionary(i => i.Id);
        var variantesVigentes = vigentes.Values.Select(i => i.VarianteId).ToHashSet();
        var dados = input.ItensCorrigidos!;
        if (dados.Count is < 1 or > 50 || dados.Any(i => i is null || i.Quantidade <= 0 ||
            !i.PrecoUnitarioCentavos.HasValue || !i.DescontoCentavos.HasValue ||
            (i.Id.HasValue
                ? !vigentes.ContainsKey(i.Id.Value) || i.ProdutoId.HasValue || i.VarianteId.HasValue
                : !i.ProdutoId.HasValue || !i.VarianteId.HasValue || variantesVigentes.Contains(i.VarianteId.Value))))
            throw new ArgumentException("Confira os itens vigentes, as quantidades e os produtos incluídos.");

        var ids = dados.Select(i => i.Id is { } id ? vigentes[id].VarianteId : i.VarianteId!.Value).ToArray();
        if (ids.Distinct().Count() != ids.Length)
            throw new ArgumentException("Informe somente uma linha por variante.");
        var quantidadesNovas = dados.Select((i, index) => (Id: ids[index], i.Quantidade))
            .ToDictionary(i => i.Id, i => i.Quantidade);
        var quantidadesAntigas = vigentes.Values.ToDictionary(i => i.VarianteId, i => i.Quantidade);
        var afetadas = ids.Concat(variantesVigentes).Distinct().Where(id =>
            quantidadesNovas.GetValueOrDefault(id) != quantidadesAntigas.GetValueOrDefault(id)).Order().ToArray();
        foreach (var id in afetadas) await AdquirirLockVarianteAsync(id, ct);
        if (afetadas.Length > 0) agora = await _dbContext.ObterAgoraReservasUtcAsync(ct);

        var variantes = await _dbContext.ProdutoVariantes.AsNoTracking().Include(v => v.Produto)
            .Where(v => afetadas.Contains(v.Id)).ToDictionaryAsync(v => v.Id, ct);
        var linhas = dados.Select(i =>
        {
            var preco = i.PrecoUnitarioCentavos!.Value;
            var desconto = i.DescontoCentavos!.Value;
            if (i.Id is { } id) return (Item: vigentes[id], i.Quantidade, Preco: preco, Desconto: desconto);
            if (!variantes.TryGetValue(i.VarianteId!.Value, out var variante) || variante.ProdutoId != i.ProdutoId)
                throw new ArgumentException("O produto não corresponde à variante informada.");
            return (Item: new ItemVendaExterna(variante, i.Quantidade, preco, desconto), i.Quantidade,
                Preco: preco, Desconto: desconto);
        }).ToArray();
        var antes = Capturar(venda);
        var anterior = venda.Versao;
        if (!venda.CorrigirItens(LerEnum<CanalVendaExterna>(input.Canal), input.DescricaoCanal, input.DataVenda,
            input.Comprador, input.Vencimento, linhas, input.ConfirmaObrigacao)) return venda;

        _dbContext.AddRange(linhas.Where(l => !vigentes.ContainsKey(l.Item.Id)).Select(l => l.Item));
        var revisao = Guid.NewGuid();
        if (afetadas.Length > 0)
        {
            var estoque = await CarregarBaixasVendaAsync(venda, ct);
            foreach (var item in vigentes.Values.OrderBy(i => i.VarianteId))
            {
                var anteriorQuantidade = quantidadesAntigas[item.VarianteId];
                var reducao = anteriorQuantidade - quantidadesNovas.GetValueOrDefault(item.VarianteId);
                if (reducao > 0)
                    await RecomporVendaAsync(venda, item, reducao, anteriorQuantidade, revisao, estoque,
                        autor, agora, fingerprint, cancelar: false, ct);
            }

            foreach (var linha in linhas.OrderBy(l => l.Item.VarianteId))
            {
                var id = linha.Item.VarianteId;
                var acrescimo = linha.Quantidade - quantidadesAntigas.GetValueOrDefault(id);
                if (acrescimo <= 0) continue;
                if (!variantes.TryGetValue(id, out var variante) || !variante.Ativa)
                    throw new ImpedimentoEstoqueVenda($"O produto {linha.Item.NomeProduto} está inativo para esta correção.");
                var baixas = await AplicarSaidaFefoAsync(variante, acrescimo, autor, "Correção de venda externa",
                    agora, fingerprint, ordem => ChaveBaixaRevisada(revisao, linha.Item.Id, ordem), ct);
                if (baixas is null)
                    throw new ImpedimentoEstoqueVenda($"Não há unidades livres suficientes para {linha.Item.NomeProduto} — {linha.Item.NomeVariante}.");
                _dbContext.MovimentosProdutoAcabado.AddRange(baixas);
                _dbContext.AddRange(baixas.Select((m, ordem) => new BaixaVendaExterna(linha.Item.Id, m, revisao, ordem)));
            }
        }
        await RegistrarRevisaoAsync(venda, anterior, afetadas.Length > 0 ? "EdicaoItens" : "EdicaoComercial",
            motivo, autor, agora, antes, ct, revisao);
        return venda;
    }

    private async Task<EstoqueVenda> CarregarBaixasVendaAsync(VendaExterna venda, CancellationToken ct)
    {
        var variantesPorItem = venda.Itens.ToDictionary(i => i.Id, i => i.VarianteId);
        var ids = variantesPorItem.Keys.ToArray();
        var baixas = await _dbContext.Set<BaixaVendaExterna>().Where(b => ids.Contains(b.ItemId)).ToListAsync(ct);
        var origens = baixas.ToDictionary(b => b.MovimentoId);
        var idsBaixas = origens.Keys.ToArray();
        var recomposicoes = await _dbContext.Set<RecomposicaoVendaExterna>().AsNoTracking()
            .Where(r => r.VendaId == venda.Id || idsBaixas.Contains(r.BaixaOrigemId)).ToListAsync(ct);
        var revisoes = await _dbContext.Set<RevisaoVendaExterna>().Where(r => r.VendaId == venda.Id)
            .ToDictionaryAsync(r => r.Id, r => r.Numero, ct);
        const string origemInconsistente = "Não é possível confirmar a origem das movimentações desta venda.";
        if (baixas.Any(b => b.RevisaoId is { } revisao && !revisoes.ContainsKey(revisao))
            || recomposicoes.Any(r => r.VendaId != venda.Id || !revisoes.ContainsKey(r.RevisaoId)
                || !origens.TryGetValue(r.BaixaOrigemId, out var baixa)
                || r.ItemId != baixa.ItemId || r.LoteId != baixa.LoteId))
            throw new ImpedimentoEstoqueVenda(origemInconsistente);
        var idsRetornos = recomposicoes.Select(r => r.MovimentoId).ToArray();
        var movimentosRetorno = await _dbContext.MovimentosProdutoAcabado.AsNoTracking()
            .Where(m => idsRetornos.Contains(m.Id))
            .Select(m => new { m.Id, m.LoteId, m.ProdutoVarianteId, m.Quantidade, m.CondicaoDestino, m.ChaveIdempotencia })
            .ToDictionaryAsync(m => m.Id, ct);
        if (recomposicoes.Any(r => !movimentosRetorno.TryGetValue(r.MovimentoId, out var movimento)
                || movimento.ChaveIdempotencia != ChaveRecomposicao(r.RevisaoId, r.BaixaOrigemId)
                || movimento.LoteId != r.LoteId || movimento.ProdutoVarianteId != variantesPorItem[r.ItemId]
                || movimento.Quantidade != r.Quantidade || movimento.CondicaoDestino != CondicaoEstoqueProdutoAcabado.Vendavel)
            || recomposicoes.GroupBy(r => r.BaixaOrigemId)
                .Any(grupo => grupo.Sum(r => (long)r.Quantidade) > origens[grupo.Key].Quantidade))
            throw new ImpedimentoEstoqueVenda(origemInconsistente);
        var movimentosProprios = baixas.Select(b => b.MovimentoId)
            .Concat(recomposicoes.Select(r => r.MovimentoId)).ToHashSet();
        return new(baixas, recomposicoes, revisoes, movimentosProprios);
    }

    private async Task RecomporVendaAsync(VendaExterna venda, ItemVendaExterna item, int quantidade,
        int quantidadeAnterior, Guid revisao, EstoqueVenda estoque, Guid autor, DateTimeOffset agora,
        byte[] fingerprint, bool cancelar, CancellationToken ct)
    {
        ImpedimentoEstoqueVenda Impedimento() => new(
            $"Não é possível devolver {item.NomeProduto} — {item.NomeVariante} ao lote original com segurança.");
        var baixas = estoque.Baixas.Where(b => b.ItemId == item.Id).Select(b =>
        {
            var retornos = estoque.Recomposicoes.Where(r => r.BaixaOrigemId == b.MovimentoId).ToArray();
            var recomposta = retornos.Length == 0 && b.MovimentoCancelamentoId.HasValue
                ? b.Quantidade : retornos.Sum(r => (long)r.Quantidade);
            if (recomposta > b.Quantidade || retornos.Any(r => r.ItemId != item.Id || r.LoteId != b.LoteId))
                throw Impedimento();
            return (Baixa: b, Liquida: b.Quantidade - (int)recomposta, Retornos: retornos);
        }).Where(b => b.Liquida > 0).ToArray();
        if (baixas.Sum(b => (long)b.Liquida) != quantidadeAnterior || quantidade > quantidadeAnterior)
            throw Impedimento();
        if (!await _dbContext.ProdutoVariantes.AnyAsync(v => v.Id == item.VarianteId && v.Ativa, ct))
            throw Impedimento();

        var lotes = baixas.Select(b => b.Baixa.LoteId).Distinct().ToArray();
        var movimentos = await _dbContext.MovimentosProdutoAcabado.AsNoTracking()
            .Where(m => m.ProdutoVarianteId == item.VarianteId && lotes.Contains(m.LoteId)).ToListAsync(ct);
        var registros = movimentos.ToDictionary(m => m.Id);
        var restantes = quantidade;
        var grupos = baixas.GroupBy(b => b.Baixa.RevisaoId is { } id
            ? estoque.Revisoes.GetValueOrDefault(id, -1) : 0).OrderByDescending(g => g.Key);
        foreach (var grupo in grupos)
        {
            if (restantes == 0) break;
            if (grupo.Key < 0) throw Impedimento();
            var ordenadas = grupo.Select(b => (Dados: b,
                Ordem: OrdemDaBaixa(b.Baixa, registros.GetValueOrDefault(b.Baixa.MovimentoId)))).ToArray();
            var ordemConhecida = ordenadas.All(b => b.Ordem.HasValue) &&
                ordenadas.Select(b => b.Ordem).Distinct().Count() == ordenadas.Length;
            if (!ordemConhecida && ordenadas.Length > 1 && restantes < grupo.Sum(b => (long)b.Liquida))
                throw new ImpedimentoEstoqueVenda("A ordem dos lotes da baixa antiga não pôde ser confirmada para uma devolução parcial.");

            foreach (var (dados, _) in ordenadas.OrderByDescending(b => b.Ordem).ThenBy(b => b.Dados.Baixa.MovimentoId))
            {
                if (restantes == 0) break;
                var baixa = dados.Baixa;
                var original = registros.GetValueOrDefault(baixa.MovimentoId);
                var lote = await _dbContext.LotesProdutoAcabado.AsNoTracking().SingleOrDefaultAsync(l => l.Id == baixa.LoteId, ct);
                var saldo = await _dbContext.SaldosProdutoAcabado
                    .SingleOrDefaultAsync(s => s.LoteId == baixa.LoteId && s.ProdutoVarianteId == item.VarianteId, ct);
                var historico = movimentos.Where(m => m.LoteId == baixa.LoteId).ToArray();
                if (lote is null || saldo is null || !lote.EstaValidoEm(_calendario.ObterDataEm(agora)) ||
                    original is null || original.LoteId != baixa.LoteId || original.Quantidade != baixa.Quantidade ||
                    original.Tipo != TipoMovimentoProdutoAcabado.SaidaManual || !BaixaCorrespondeAoMovimento(baixa, original) ||
                    original.CondicaoOrigem != CondicaoEstoqueProdutoAcabado.Vendavel || original.ReservaProdutoAcabadoId.HasValue ||
                    dados.Retornos.Any(r => !registros.TryGetValue(r.MovimentoId, out var m)
                        || m.LoteId != baixa.LoteId || m.Quantidade != r.Quantidade ||
                        m.CondicaoDestino != CondicaoEstoqueProdutoAcabado.Vendavel) ||
                    historico.Any(m => m.RegistradoEmUtc >= original.RegistradoEmUtc && !estoque.MovimentosProprios.Contains(m.Id)))
                    throw Impedimento();

                var devolver = Math.Min(restantes, dados.Liquida);
                var chave = ChaveRecomposicao(revisao, baixa.MovimentoId);
                var integral = cancelar && devolver == baixa.Quantidade;
                var movimento = integral
                    ? saldo.Estornar(lote, original, historico, autor, "Cancelamento de venda externa", agora, chave, fingerprint)
                    : saldo.RegistrarEntrada(lote, devolver, CondicaoEstoqueProdutoAcabado.Vendavel,
                        TipoMovimentoProdutoAcabado.EntradaManual, autor, "Recomposição de venda externa", agora, chave, fingerprint);
                if (integral) baixa.VincularCancelamento(movimento);
                _dbContext.MovimentosProdutoAcabado.Add(movimento);
                _dbContext.Add(new RecomposicaoVendaExterna(movimento.Id, venda.Id, item.Id, revisao, baixa.MovimentoId,
                    baixa.LoteId, devolver, autor, agora.ToUniversalTime(), quantidade - restantes));
                restantes -= devolver;
            }
        }
        if (restantes != 0) throw Impedimento();
    }

    private static string ChaveRecomposicao(Guid revisao, Guid baixa) => $"recompor-venda:{revisao:N}:{baixa:N}";

    private static string ChaveBaixaRevisada(Guid revisao, Guid item, int ordem) => $"venda-revisao:{revisao:N}:{item:N}:{ordem}";

    private static bool BaixaCorrespondeAoMovimento(BaixaVendaExterna baixa, MovimentoProdutoAcabado movimento) =>
        baixa.RevisaoId is { } revisao
            ? baixa.Ordem is { } ordem && movimento.ChaveIdempotencia == ChaveBaixaRevisada(revisao, baixa.ItemId, ordem)
            : !movimento.ChaveIdempotencia.StartsWith("venda:", StringComparison.Ordinal)
                || movimento.ChaveIdempotencia.StartsWith($"venda:{baixa.ItemId:N}:", StringComparison.Ordinal);

    private static int? OrdemDaBaixa(BaixaVendaExterna baixa, MovimentoProdutoAcabado? movimento)
    {
        if (baixa.Ordem.HasValue) return baixa.Ordem;
        var prefixo = $"venda:{baixa.ItemId:N}:";
        var chave = movimento?.ChaveIdempotencia;
        return chave is not null && chave.StartsWith(prefixo, StringComparison.Ordinal) &&
            int.TryParse(chave.AsSpan(prefixo.Length), out var ordem) && ordem >= 0 ? ordem : null;
    }

    private sealed record EstoqueVenda(List<BaixaVendaExterna> Baixas, List<RecomposicaoVendaExterna> Recomposicoes,
        Dictionary<Guid, int> Revisoes, HashSet<Guid> MovimentosProprios);
    private sealed class ImpedimentoEstoqueVenda(string mensagem) : InvalidOperationException(mensagem);
}

internal sealed record RecomposicaoVendaExterna(Guid MovimentoId, Guid VendaId, Guid ItemId, Guid RevisaoId,
    Guid BaixaOrigemId, Guid LoteId, int Quantidade, Guid AutorId, DateTimeOffset RegistradaEmUtc, int Ordem);
