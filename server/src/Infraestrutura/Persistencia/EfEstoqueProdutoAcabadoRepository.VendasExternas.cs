using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xaquiamuni.Aplicacao.Estoque;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Infraestrutura.Persistencia;

public sealed partial class EfEstoqueProdutoAcabadoRepository : IGerenciarVendasExternas
{
    private IQueryable<VendaExterna> VendasComDetalhes() => _dbContext.Set<VendaExterna>()
        .Include(v => v.Itens).Include(v => v.Recebimentos).Include(v => v.Correcoes).Include(v => v.Devolucoes).AsSplitQuery();

    public async Task<IReadOnlyList<ResumoVendaExterna>> ListarAsync(CanalVendaExterna? canal,
        SituacaoVendaExterna? situacao, string? pagamento, int pagina, CancellationToken ct)
    {
        var consulta = _dbContext.Set<VendaExterna>().AsNoTracking()
            .Where(v => (!canal.HasValue || v.Canal == canal) && (!situacao.HasValue || v.Situacao == situacao));
        if (pagamento is not null)
        {
            var valores = consulta.Select(v => new
            {
                Venda = v,
                Liquido = v.Recebimentos.Where(r => !v.Correcoes.Any(c => c.RecebimentoId == r.Id))
                    .Sum(r => r.ValorCentavos) - v.Devolucoes.Sum(d => d.ValorCentavos),
            });
            consulta = (pagamento == "ADevolver"
                ? valores.Where(x => x.Liquido > (x.Venda.Situacao == SituacaoVendaExterna.Cancelada ? 0 : x.Venda.TotalCentavos))
                : valores.Where(x => x.Venda.Situacao == SituacaoVendaExterna.Registrada &&
                    (pagamento == "Paga" ? x.Liquido == x.Venda.TotalCentavos :
                     pagamento == "Pendente" ? x.Liquido == 0 : x.Liquido > 0 && x.Liquido < x.Venda.TotalCentavos)))
                .Select(x => x.Venda);
        }
        var vendas = await consulta.Include(v => v.Recebimentos).Include(v => v.Correcoes).Include(v => v.Devolucoes)
            .AsSplitQuery().OrderByDescending(v => v.DataVenda).ThenByDescending(v => v.Id)
            .Skip((pagina - 1) * 50).Take(50).ToListAsync(ct);
        return vendas.Select(v => ResumoVendaExterna.De(v) with { Comprador = v.Comprador }).ToArray();
    }

    public async Task<DetalheVendaExterna?> ConsultarAsync(Guid id, CancellationToken ct)
    {
        var venda = await VendasComDetalhes().AsNoTracking().SingleOrDefaultAsync(v => v.Id == id, ct);
        if (venda is null) return null;
        var itens = venda.Itens.Select(i => i.Id).ToArray();
        var baixas = await _dbContext.Set<BaixaVendaExterna>().AsNoTracking()
            .Where(b => itens.Contains(b.ItemId)).OrderBy(b => b.ItemId).ThenBy(b => b.LoteId).ToListAsync(ct);
        var temCorrecoes = await _dbContext.Set<RevisaoVendaExterna>().AnyAsync(r => r.VendaId == id && (r.Tipo == "EdicaoComercial" || r.Tipo == "EdicaoItens"), ct);
        return new(ResumoVendaExterna.De(venda), venda.Comprador, venda.DescricaoCanal, venda.Vencimento,
            venda.ResponsavelId, venda.CriadaEmUtc, venda.CanceladaPorId, venda.CanceladaEmUtc, venda.MotivoCancelamento,
            venda.Itens.Where(i => i.Vigente).OrderBy(i => i.Id).Select(DetalharItem).ToArray(),
            DetalharRecebimentos(venda),
            baixas.Select(b => new BaixaVendaExternaDetalhe(b.ItemId, b.LoteId, b.MovimentoId, b.Quantidade,
                b.MovimentoCancelamentoId)).ToArray()) { TemCorrecoes = temCorrecoes, Financeiro = SituacaoFinanceiraVendaExterna.De(venda), Devolucoes = DetalharDevolucoes(venda),
            ItensHistoricos = venda.Itens.Where(i => !i.Vigente).OrderBy(i => i.Id).Select(DetalharItem).ToArray() };
    }

    public async Task<ResumoVendaExterna?> ConsultarTentativaAsync(Guid autor, Guid chave, string operacao, CancellationToken ct)
    {
        var tentativa = await _dbContext.Set<OperacaoVendaExterna>().AsNoTracking()
            .SingleOrDefaultAsync(o => o.ResponsavelId == autor && o.Chave == chave && o.Tipo == operacao, ct);
        return tentativa is null ? null : JsonSerializer.Deserialize<ResumoVendaExterna>(tentativa.Resultado);
    }

    public async Task<PaginaHistoricoVendaExterna?> ConsultarHistoricoAsync(Guid id, int pagina, CancellationToken ct)
    {
        if (!await _dbContext.Set<VendaExterna>().AnyAsync(v => v.Id == id, ct)) return null;
        const int tamanho = 20;
        var revisoes = await _dbContext.Set<RevisaoVendaExterna>().AsNoTracking().Where(r => r.VendaId == id)
            .OrderByDescending(r => r.Numero).Skip((pagina - 1) * tamanho).Take(tamanho + 1).ToListAsync(ct);
        var ids = revisoes.Take(tamanho).Select(r => r.Id).ToArray();
        var baixas = await _dbContext.Set<BaixaVendaExterna>().AsNoTracking()
            .Where(b => b.RevisaoId.HasValue && ids.Contains(b.RevisaoId.Value)).ToListAsync(ct);
        var retornos = await _dbContext.Set<RecomposicaoVendaExterna>().AsNoTracking()
            .Where(r => ids.Contains(r.RevisaoId)).ToListAsync(ct);
        return new(revisoes.Take(tamanho).Select(r => new RevisaoVendaExternaDto(r.Id, r.Numero, r.Tipo, r.VersaoAnterior,
            r.VersaoResultante, r.Motivo, r.AutorId, r.RegistradaEmUtc,
            JsonSerializer.Deserialize<EstadoComercialVendaExterna>(r.Antes)!,
            JsonSerializer.Deserialize<EstadoComercialVendaExterna>(r.Depois)!)
        {
            Movimentos = baixas.Where(b => b.RevisaoId == r.Id).OrderBy(b => b.ItemId).ThenBy(b => b.Ordem)
                .Select(b => new MovimentoRevisaoVendaExternaDto("Baixa", b.MovimentoId, b.ItemId, b.LoteId, b.MovimentoId, b.Quantidade))
                .Concat(retornos.Where(m => m.RevisaoId == r.Id).OrderBy(m => m.ItemId).ThenBy(m => m.Ordem)
                    .Select(m => new MovimentoRevisaoVendaExternaDto("Recomposicao", m.MovimentoId, m.ItemId, m.LoteId,
                        m.BaixaOrigemId, m.Quantidade))).ToArray(),
        }).ToArray(), revisoes.Count > tamanho);
    }

    public Task<VendaExternaResultado> CorrigirAsync(Guid id, CorrigirVendaExternaInput input, Guid autor, Guid chave,
        Guid versao, CancellationToken ct) =>
        ExecutarVendaAsync(id, "editar", input, autor, chave, async (venda, agora, fingerprint) =>
        {
            var motivo = input.Motivo?.Trim();
            if (string.IsNullOrEmpty(motivo) || motivo.Length > 500 || motivo.Any(char.IsControl))
                throw new ArgumentException("Informe um motivo de 1 a 500 caracteres, sem caracteres de controle.");
            if (input.ItensCorrigidos is not null)
            {
                if (input.Itens is not null) throw new ArgumentException("Informe somente um conjunto de itens.");
                return await CorrigirConjuntoAsync(venda!, input, motivo, autor, agora, fingerprint, ct);
            }
            if (input.Itens is not { Count: >= 1 and <= 50 } ||
                input.Itens.Any(i => i is null || i.Id == Guid.Empty || !i.PrecoUnitarioCentavos.HasValue || !i.DescontoCentavos.HasValue) ||
                input.Itens.Select(i => i.Id).Distinct().Count() != input.Itens.Count)
                throw new ArgumentException("Informe o preco e o desconto de cada item existente, uma unica vez.");
            var antes = Capturar(venda!);
            var anterior = venda!.Versao;
            if (venda.Corrigir(LerEnum<CanalVendaExterna>(input.Canal), input.DescricaoCanal, input.DataVenda,
                input.Comprador, input.Vencimento, input.Itens.ToDictionary(i => i.Id,
                    i => (i.PrecoUnitarioCentavos!.Value, i.DescontoCentavos!.Value)), input.ConfirmaObrigacao))
                await RegistrarRevisaoAsync(venda, anterior, "EdicaoComercial", motivo, autor, agora, antes, ct);
            return venda;
        }, ct, versao);

    private static EstadoComercialVendaExterna Capturar(VendaExterna venda)
    {
        var resumo = ResumoVendaExterna.De(venda);
        return new(3, venda.DataVenda, resumo.Canal, venda.DescricaoCanal, venda.Comprador, venda.Vencimento,
            resumo.Situacao, resumo.TotalCentavos, resumo.RecebidoCentavos, resumo.SaldoCentavos,
            venda.Itens.Where(i => i.Vigente).OrderBy(i => i.Id).Select(DetalharItem).ToArray())
        {
            Financeiro = SituacaoFinanceiraVendaExterna.De(venda),
            Recebimentos = DetalharRecebimentos(venda),
            Devolucoes = DetalharDevolucoes(venda),
        };
    }

    private static ItemVendaExternaDetalhe DetalharItem(ItemVendaExterna i) =>
        new(i.Id, i.ProdutoId, i.VarianteId, i.NomeProduto, i.NomeVariante, i.Quantidade,
            i.PrecoUnitarioCentavos, i.DescontoCentavos, i.SubtotalCentavos);

    private async Task RegistrarRevisaoAsync(VendaExterna venda, Guid anterior, string tipo, string motivo,
        Guid autor, DateTimeOffset agora, EstadoComercialVendaExterna antes, CancellationToken ct, Guid? id = null)
    {
        venda.AtualizarOrigemObrigacao(agora);
        var ultima = await _dbContext.Set<RevisaoVendaExterna>().Where(r => r.VendaId == venda.Id)
            .MaxAsync(r => (int?)r.Numero, ct) ?? 0;
        _dbContext.Add(new RevisaoVendaExterna(id ?? Guid.NewGuid(), venda.Id, checked(ultima + 1), tipo, anterior,
            venda.Versao, motivo, autor, agora.ToUniversalTime(), JsonSerializer.Serialize(antes),
            JsonSerializer.Serialize(Capturar(venda))));
    }

    public Task<VendaExternaResultado> CriarAsync(CriarVendaExternaInput input, Guid autor, Guid chave, CancellationToken ct) =>
        ExecutarVendaAsync(null, "criar", input, autor, chave, async (_, agora, fingerprint) =>
        {
            if (input.Itens is not { Count: >= 1 and <= 50 } ||
                input.Itens.Any(i => i is null || i.VarianteId == Guid.Empty || i.ProdutoId == Guid.Empty) ||
                input.Itens.Select(i => i.VarianteId).Distinct().Count() != input.Itens.Count)
                throw new ArgumentException("Informe de um a 50 itens, com uma linha por variante.");

            var ids = input.Itens.Select(i => i.VarianteId).Order().ToArray();
            foreach (var id in ids) await AdquirirLockVarianteAsync(id, ct);
            // Read the clock after locks so the cutoff used by FEFO is not stale.
            agora = await _dbContext.ObterAgoraReservasUtcAsync(ct);
            var variantes = await _dbContext.ProdutoVariantes.AsNoTracking().Include(v => v.Produto)
                .Where(v => ids.Contains(v.Id)).ToDictionaryAsync(v => v.Id, ct);
            var itens = input.Itens.Select(i =>
            {
                if (!variantes.TryGetValue(i.VarianteId, out var variante) || variante.ProdutoId != i.ProdutoId)
                    throw new ArgumentException("O produto não corresponde à variante informada.");
                return new ItemVendaExterna(variante, i.Quantidade, i.PrecoUnitarioCentavos, i.DescontoCentavos);
            }).ToArray();
            var venda = VendaExterna.Criar(LerEnum<CanalVendaExterna>(input.Canal), input.DescricaoCanal,
                input.DataVenda, input.Comprador, input.Vencimento, itens, autor, agora);
            if (input.RecebimentoInicial is { } pagamento) RegistrarRecebimento(venda, pagamento, autor, chave, agora);
            venda.ValidarComprador();
            _dbContext.Add(venda);
            foreach (var item in itens.OrderBy(i => i.VarianteId))
            {
                var movimentos = await AplicarSaidaFefoAsync(variantes[item.VarianteId], item.Quantidade, autor,
                    "Venda externa", agora, fingerprint, indice => $"venda:{item.Id:N}:{indice}", ct);
                if (movimentos is null)
                    throw new InvalidOperationException($"Saldo livre insuficiente para {item.NomeProduto} — {item.NomeVariante}.");
                _dbContext.MovimentosProdutoAcabado.AddRange(movimentos);
                _dbContext.AddRange(movimentos.Select(m => new BaixaVendaExterna(item.Id, m)));
            }
            return venda;
        }, ct);

    public Task<VendaExternaResultado> ReceberAsync(Guid id, ReceberVendaExternaInput input, Guid autor,
        Guid chave, CancellationToken ct, Guid versao) =>
        ExecutarVendaAsync(id, "receber", input, autor, chave, (venda, agora, _) =>
        {
            _dbContext.Add(RegistrarRecebimento(venda!, input, autor, chave, agora));
            return Task.FromResult(venda!);
        }, ct, versao);

    public Task<VendaExternaResultado> CancelarAsync(Guid id, CancelarVendaExternaInput input, Guid autor,
        Guid chave, CancellationToken ct, Guid versao) =>
        ExecutarVendaAsync(id, "cancelar", input, autor, chave, async (venda, agora, fingerprint) =>
        {
            var itens = venda!.Itens.Where(i => i.Vigente).OrderBy(i => i.VarianteId).ToArray();
            foreach (var item in itens) await AdquirirLockVarianteAsync(item.VarianteId, ct);
            agora = await _dbContext.ObterAgoraReservasUtcAsync(ct);
            var antes = Capturar(venda);
            var anterior = venda.Versao;
            if (input.Tipo is not ("RegistroIncorreto" or "VendaReal"))
                throw new InvalidOperationException("Informe se o registro estava incorreto ou se uma venda real foi cancelada.");
            if (input.Tipo == "VendaReal" && !input.RetornoFisicoConfirmado)
                throw new InvalidOperationException("Confirme que os produtos nao sairam ou retornaram em condicoes de revenda.");
            if (venda.RecebidoCentavos > 0 && input.Tipo != "VendaReal")
                throw new InvalidOperationException("Trate os recebimentos incorretos ou confirme o cancelamento de uma venda real.");
            venda.Cancelar(MotivoFinanceiro(input.Motivo, true), autor, agora, input.RetornoFisicoConfirmado, input.ConfirmaObrigacao);
            var revisao = Guid.NewGuid();
            var estoque = await CarregarBaixasVendaAsync(venda, ct);
            foreach (var item in itens)
                await RecomporVendaAsync(venda, item, item.Quantidade, item.Quantidade, revisao, estoque,
                    autor, agora, fingerprint, cancelar: true, ct);
            await RegistrarRevisaoAsync(venda, anterior, "Cancelamento", venda.MotivoCancelamento!, autor, agora, antes, ct, revisao);
            return venda;
        }, ct, versao);

    private async Task<VendaExternaResultado> ExecutarVendaAsync<T>(Guid? id, string tipo, T input, Guid autor, Guid chave,
        Func<VendaExterna?, DateTimeOffset, byte[], Task<VendaExterna>> aplicar, CancellationToken ct, Guid? versao = null)
    {
        if (id == Guid.Empty || autor == Guid.Empty || chave == Guid.Empty)
            return new(VendaExternaStatus.Invalida, Erro: "Informe identificadores válidos.");
        var legado = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { id, tipo, input }));
        var fingerprint = versao.HasValue
            ? SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { id, tipo, input, versao }))
            : legado;
        var impressao = Convert.ToHexString(fingerprint);
        await using var transacao = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, ct);
        try
        {
            await AdquirirLockAsync($"external-sale-key:{autor:D}:{chave:D}", ct);
            var anterior = await _dbContext.Set<OperacaoVendaExterna>().AsNoTracking()
                .SingleOrDefaultAsync(o => o.ResponsavelId == autor && o.Chave == chave, ct);
            if (anterior is not null)
                return (anterior.Fingerprint == impressao || anterior.Fingerprint == Convert.ToHexString(legado))
                    ? new(VendaExternaStatus.Repetida, JsonSerializer.Deserialize<ResumoVendaExterna>(anterior.Resultado))
                    : new(VendaExternaStatus.Conflito, Erro: "A chave já foi usada com outros dados.");

            VendaExterna? venda = null;
            if (id.HasValue)
            {
                await AdquirirLockAsync($"external-sale:{id:D}", ct);
                venda = await VendasComDetalhes().SingleOrDefaultAsync(v => v.Id == id, ct);
                if (venda is null) return new(VendaExternaStatus.Ausente);
                if (versao.HasValue && venda.Versao != versao) return new(VendaExternaStatus.VersaoDesatualizada);
            }
            var agora = await _dbContext.ObterAgoraReservasUtcAsync(ct);
            venda = await aplicar(venda, agora, fingerprint);
            var resumo = ResumoVendaExterna.De(venda);
            _dbContext.Add(new OperacaoVendaExterna(autor, chave, venda.Id, tipo, impressao, JsonSerializer.Serialize(resumo)));
            await _dbContext.SaveChangesAsync(ct);
            await transacao.CommitAsync(ct);
            return new(VendaExternaStatus.Sucesso, resumo);
        }
        catch (ArgumentException erro) { return new(VendaExternaStatus.Invalida, Erro: erro.Message); }
        catch (OverflowException) { return new(VendaExternaStatus.Invalida, Erro: "Os valores excedem o limite suportado."); }
        catch (ImpedimentoEstoqueVenda erro) { return new(VendaExternaStatus.EstoqueInelegivel, Erro: erro.Message); }
        catch (InvalidOperationException erro) { return new(VendaExternaStatus.Conflito, Erro: erro.Message); }
        catch (DbUpdateException erro) when (erro is DbUpdateConcurrencyException || IsUniqueViolation(erro))
        { return new(VendaExternaStatus.Conflito, Erro: "Outra operação alterou a venda ou o estoque."); }
        catch (SqlException erro) when (erro.Number is 1205 or 1222 or 51000)
        { return new(VendaExternaStatus.Conflito, Erro: "Outra operação está alterando o estoque. Repita com a mesma chave."); }
        finally { _dbContext.ChangeTracker.Clear(); }
    }

    private static RecebimentoVendaExterna RegistrarRecebimento(VendaExterna venda, ReceberVendaExternaInput input,
        Guid autor, Guid chave, DateTimeOffset agora) =>
        venda.Receber(input.ValorCentavos, input.Data, LerEnum<MeioRecebimentoVendaExterna>(input.Meio), autor, chave, agora);

    private static T LerEnum<T>(string texto) where T : struct, Enum =>
        Enum.TryParse<T>(texto, out var valor) && Enum.IsDefined(valor) && valor.ToString() == texto
            ? valor : throw new ArgumentException($"Informe {string.Join(", ", Enum.GetNames<T>())}.");
}

internal sealed record OperacaoVendaExterna(Guid ResponsavelId, Guid Chave, Guid VendaId, string Tipo,
    string Fingerprint, string Resultado);


internal sealed record RevisaoVendaExterna(Guid Id, Guid VendaId, int Numero, string Tipo, Guid VersaoAnterior,
    Guid VersaoResultante, string Motivo, Guid AutorId, DateTimeOffset RegistradaEmUtc, string Antes, string Depois);
