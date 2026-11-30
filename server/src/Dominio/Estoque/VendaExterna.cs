using Xaquiamuni.Dominio.Entidades;

namespace Xaquiamuni.Dominio.Estoque;

public enum CanalVendaExterna { Presencial = 1, Feira, WhatsApp, Outro }
public enum MeioRecebimentoVendaExterna { Pix = 1, Dinheiro, Cartao, Outro }
public enum SituacaoVendaExterna { Registrada = 1, Cancelada }

public sealed class VendaExterna
{
    private readonly List<ItemVendaExterna> _itens = [];
    private readonly List<RecebimentoVendaExterna> _recebimentos = [];
    private readonly List<CorrecaoRecebimentoVendaExterna> _correcoes = [];
    private readonly List<DevolucaoVendaExterna> _devolucoes = [];
    public Guid Id { get; private set; }
    public CanalVendaExterna Canal { get; private set; }
    public string? DescricaoCanal { get; private set; }
    public DateOnly DataVenda { get; private set; }
    public string? Comprador { get; private set; }
    public DateOnly? Vencimento { get; private set; }
    public long TotalCentavos { get; private set; }
    public SituacaoVendaExterna Situacao { get; private set; }
    public Guid ResponsavelId { get; private set; }
    public DateTimeOffset CriadaEmUtc { get; private set; }
    public Guid Versao { get; private set; }
    public Guid? CanceladaPorId { get; private set; }
    public DateTimeOffset? CanceladaEmUtc { get; private set; }
    public string? MotivoCancelamento { get; private set; }
    public IReadOnlyList<ItemVendaExterna> Itens => _itens.AsReadOnly();
    public IReadOnlyList<RecebimentoVendaExterna> Recebimentos => _recebimentos.AsReadOnly();
    public IReadOnlyList<CorrecaoRecebimentoVendaExterna> Correcoes => _correcoes.AsReadOnly();
    public IReadOnlyList<DevolucaoVendaExterna> Devolucoes => _devolucoes.AsReadOnly();
    public DateTimeOffset? ObrigacaoDesdeUtc { get; private set; }
    private IEnumerable<RecebimentoVendaExterna> Vigentes =>
        _recebimentos.Where(r => !_correcoes.Any(c => c.RecebimentoId == r.Id));
    public long RecebidoCentavos => Vigentes.Sum(r => r.ValorCentavos);
    public long DevolvidoCentavos => _devolucoes.Sum(r => r.ValorCentavos);
    public long LiquidoRecebidoCentavos => RecebidoCentavos - DevolvidoCentavos;
    private long CobrancaCentavos => Situacao == SituacaoVendaExterna.Cancelada ? 0 : TotalCentavos;
    public long SaldoCentavos => Math.Max(0, CobrancaCentavos - LiquidoRecebidoCentavos);
    public long ADevolverCentavos => Math.Max(0, LiquidoRecebidoCentavos - CobrancaCentavos);
    public string SituacaoPagamento => ADevolverCentavos > 0 ? "ADevolver" :
        Situacao == SituacaoVendaExterna.Cancelada ? "Cancelada" :
        SaldoCentavos == 0 ? "Paga" : LiquidoRecebidoCentavos == 0 ? "Pendente" : "Parcial";

    public void AtualizarOrigemObrigacao(DateTimeOffset agora) =>
        ObrigacaoDesdeUtc = ADevolverCentavos > 0 ? ObrigacaoDesdeUtc ?? agora.ToUniversalTime() : null;

    public CorrecaoRecebimentoVendaExterna CorrigirRecebimento(Guid recebimentoId, long? valor, DateOnly data,
        MeioRecebimentoVendaExterna meio, Guid autor, Guid chave, DateTimeOffset agora, Guid revisaoId)
    {
        var original = Vigentes.SingleOrDefault(r => r.Id == recebimentoId)
            ?? throw new InvalidOperationException("O recebimento não está mais vigente.");
        if (valor.HasValue && (valor <= 0 || data < DataVenda || !Enum.IsDefined(meio)))
            throw new ArgumentException("Confira valor, data e meio do recebimento.");
        if (_devolucoes.Any(d => d.RecebimentoId == original.Id))
            throw new InvalidOperationException("Esse recebimento está ligado a uma devolução já registrada.");
        var restantes = Vigentes.Where(r => r.Id != original.Id).ToArray();
        var novoTotal = checked(restantes.Sum(r => r.ValorCentavos) + (valor ?? 0));
        foreach (var dia in _devolucoes.Select(d => d.Data).Distinct())
        {
            var disponivel = checked(restantes.Where(r => r.Data <= dia).Sum(r => r.ValorCentavos)
                + (valor.HasValue && data <= dia ? valor.Value : 0));
            if (disponivel < _devolucoes.Where(d => d.Data <= dia).Sum(d => d.ValorCentavos))
                throw new InvalidOperationException("A correção comprometeria uma devolução já registrada.");
        }
        if (Situacao == SituacaoVendaExterna.Registrada && novoTotal - DevolvidoCentavos < TotalCentavos && Comprador is null)
            throw new ArgumentException("Informe o comprador da venda antes de abrir um saldo a receber.");
        var substituto = valor.HasValue ? new RecebimentoVendaExterna(Id, valor.Value, data, meio, autor, chave,
            agora.ToUniversalTime()) : null;
        if (substituto is not null) _recebimentos.Add(substituto);
        var correcao = new CorrecaoRecebimentoVendaExterna(original.Id, Id, substituto?.Id, revisaoId);
        _correcoes.Add(correcao);
        Versao = Guid.NewGuid();
        return correcao;
    }

    public DevolucaoVendaExterna Devolver(long valor, DateOnly data, MeioRecebimentoVendaExterna meio,
        Guid? recebimentoId, string? referencia, Guid revisaoId)
    {
        if (valor <= 0 || valor > ADevolverCentavos || data < DataVenda || !Enum.IsDefined(meio)
            || Vigentes.Any(r => r.Data > data) || _devolucoes.Any(d => d.Data > data))
            throw new ArgumentException("Confira a data e o valor pendente de devolução.");
        if (recebimentoId is { } id)
        {
            var recebido = Vigentes.SingleOrDefault(r => r.Id == id);
            if (recebido is null || valor > recebido.ValorCentavos - _devolucoes.Where(d => d.RecebimentoId == id).Sum(d => d.ValorCentavos))
                throw new ArgumentException("Confira o recebimento vinculado à devolução.");
        }
        var devolucao = new DevolucaoVendaExterna(Guid.NewGuid(), Id, valor, data, meio, recebimentoId, Texto(referencia, 120), revisaoId);
        _devolucoes.Add(devolucao);
        Versao = Guid.NewGuid();
        return devolucao;
    }

    private VendaExterna() { }

    public static VendaExterna Criar(CanalVendaExterna canal, string? descricao, DateOnly data, string? comprador,
        DateOnly? vencimento, IEnumerable<ItemVendaExterna> itens, Guid autor, DateTimeOffset agora)
    {
        descricao = Texto(descricao, 100);
        comprador = Texto(comprador, 160);
        if (!Enum.IsDefined(canal) || (canal == CanalVendaExterna.Outro) != (descricao is not null) ||
            data == default || vencimento < data || autor == Guid.Empty)
            throw new ArgumentException("Confira canal, data da venda, vencimento e responsável.");
        var venda = new VendaExterna
        {
            Id = Guid.NewGuid(), Canal = canal, DescricaoCanal = descricao, DataVenda = data,
            Comprador = comprador, Vencimento = vencimento, ResponsavelId = autor,
            CriadaEmUtc = agora.ToUniversalTime(), Versao = Guid.NewGuid(), Situacao = SituacaoVendaExterna.Registrada,
        };
        venda._itens.AddRange(itens);
        if (venda._itens.Count is < 1 or > 50 || venda._itens.Select(i => i.VarianteId).Distinct().Count() != venda._itens.Count)
            throw new ArgumentException("Informe de um a 50 itens, com uma linha por variante.");
        venda.TotalCentavos = venda._itens.Sum(i => i.SubtotalCentavos);
        if (venda.TotalCentavos <= 0)
            throw new ArgumentException("O total da venda deve ser positivo.");
        return venda;
    }

    public void ValidarComprador()
    {
        if (SaldoCentavos > 0 && Comprador is null)
            throw new ArgumentException("Informe o nome ou a referência do comprador para a venda com saldo a receber.");
    }

    public RecebimentoVendaExterna Receber(long valor, DateOnly data, MeioRecebimentoVendaExterna meio, Guid autor, Guid chave, DateTimeOffset agora)
    {
        if (Situacao != SituacaoVendaExterna.Registrada || valor > SaldoCentavos)
            throw new InvalidOperationException("A venda não aceita este valor de recebimento.");
        if (valor <= 0 || data < DataVenda || !Enum.IsDefined(meio) || autor == Guid.Empty || chave == Guid.Empty)
            throw new ArgumentException("Confira valor, data e meio do recebimento.");
        var recebimento = new RecebimentoVendaExterna(Id, valor, data, meio, autor, chave, agora.ToUniversalTime());
        _recebimentos.Add(recebimento);
        Versao = Guid.NewGuid();
        return recebimento;
    }

    public bool Corrigir(CanalVendaExterna canal, string? descricao, DateOnly data, string? comprador,
        DateOnly? vencimento, IReadOnlyDictionary<Guid, (long Preco, long Desconto)> valores, bool confirmaObrigacao = false)
    {
        var vigentes = _itens.Where(i => i.Vigente).ToArray();
        if (valores.Count != vigentes.Length || vigentes.Any(i => !valores.ContainsKey(i.Id)))
            throw new ArgumentException("Informe os valores de todos os itens vigentes.");
        return CorrigirItens(canal, descricao, data, comprador, vencimento,
            vigentes.Select(i => (i, i.Quantidade, valores[i.Id].Preco, valores[i.Id].Desconto)).ToArray(), confirmaObrigacao);
    }

    public bool CorrigirItens(CanalVendaExterna canal, string? descricao, DateOnly data, string? comprador,
        DateOnly? vencimento, IReadOnlyList<(ItemVendaExterna Item, int Quantidade, long Preco, long Desconto)> linhas, bool confirmaObrigacao = false)
    {
        if (Situacao != SituacaoVendaExterna.Registrada)
            throw new InvalidOperationException("A venda cancelada não pode ser corrigida.");
        descricao = Texto(descricao, 100);
        comprador = Texto(comprador, 160);
        if (!Enum.IsDefined(canal) || (canal == CanalVendaExterna.Outro) != (descricao is not null)
            || data == default || vencimento < data || _recebimentos.Any(r => r.Data < data))
            throw new ArgumentException("Confira o canal, o vencimento e a data da venda em relação aos recebimentos.");
        if (linhas.Count is < 1 or > 50 || linhas.Any(l => !l.Item.Vigente)
            || linhas.Select(l => l.Item.VarianteId).Distinct().Count() != linhas.Count)
            throw new ArgumentException("Informe de um a 50 itens, com uma linha por variante.");
        var total = linhas.Sum(l => ItemVendaExterna.CalcularSubtotal(l.Quantidade, l.Preco, l.Desconto));
        if (total <= 0)
            throw new ArgumentException("O total da venda deve ser positivo.");
        if (Math.Max(0, LiquidoRecebidoCentavos - total) > ADevolverCentavos && !confirmaObrigacao)
            throw new ArgumentException("Confirme o valor que precisa ser devolvido. A devolucao deve ser registrada separadamente.");
        if (total > LiquidoRecebidoCentavos && comprador is null)
            throw new ArgumentException("Informe o comprador para a venda com saldo a receber.");
        if (Canal == canal && DescricaoCanal == descricao && DataVenda == data && Comprador == comprador
            && Vencimento == vencimento && _itens.Count(i => i.Vigente) == linhas.Count
            && linhas.All(l => _itens.Contains(l.Item) &&
                (l.Quantidade, l.Preco, l.Desconto) == (l.Item.Quantidade, l.Item.PrecoUnitarioCentavos, l.Item.DescontoCentavos)))
            return false;

        Canal = canal;
        DescricaoCanal = descricao;
        DataVenda = data;
        Comprador = comprador;
        Vencimento = vencimento;
        TotalCentavos = total;
        var mantidos = linhas.Select(l => l.Item.Id).ToHashSet();
        foreach (var item in _itens.Where(i => i.Vigente && !mantidos.Contains(i.Id)))
            item.Retirar();
        foreach (var linha in linhas)
        {
            if (!_itens.Contains(linha.Item)) _itens.Add(linha.Item);
            linha.Item.CorrigirValores(linha.Quantidade, linha.Preco, linha.Desconto);
        }
        Versao = Guid.NewGuid();
        return true;
    }

    public void Cancelar(string? motivo, Guid autor, DateTimeOffset agora, bool retornoConfirmado = false, bool confirmaObrigacao = false)
    {
        if (Situacao != SituacaoVendaExterna.Registrada)
            throw new InvalidOperationException("A venda ja foi cancelada.");
        if (RecebidoCentavos > 0 && (!retornoConfirmado || (LiquidoRecebidoCentavos > 0 && !confirmaObrigacao)))
            throw new InvalidOperationException("Confirme as condicoes dos produtos e o valor a devolver antes de cancelar.");
        MotivoCancelamento = Texto(motivo, 500) ?? throw new ArgumentException("Informe o motivo do cancelamento.");
        CanceladaPorId = autor;
        CanceladaEmUtc = agora.ToUniversalTime();
        Situacao = SituacaoVendaExterna.Cancelada;
        Versao = Guid.NewGuid();
    }

    private static string? Texto(string? valor, int limite)
    {
        if (string.IsNullOrWhiteSpace(valor)) return null;
        var texto = valor.Trim();
        return texto.Length <= limite ? texto : throw new ArgumentException($"O texto deve ter até {limite} caracteres.");
    }
}

public sealed record CorrecaoRecebimentoVendaExterna(Guid RecebimentoId, Guid VendaId, Guid? SubstitutoId, Guid RevisaoId);
public sealed record DevolucaoVendaExterna(Guid Id, Guid VendaId, long ValorCentavos, DateOnly Data,
    MeioRecebimentoVendaExterna Meio, Guid? RecebimentoId, string? Referencia, Guid RevisaoId);

public sealed class ItemVendaExterna
{
    public Guid Id { get; private set; }
    public Guid ProdutoId { get; private set; }
    public Guid VarianteId { get; private set; }
    public string NomeProduto { get; private set; } = null!;
    public string NomeVariante { get; private set; } = null!;
    public bool Vigente { get; private set; } = true;
    public int Quantidade { get; private set; }
    public long PrecoUnitarioCentavos { get; private set; }
    public long DescontoCentavos { get; private set; }
    public long SubtotalCentavos { get; private set; }

    private ItemVendaExterna() { }

    public ItemVendaExterna(ProdutoVariante variante, int quantidade, long preco, long desconto)
    {
        if (!variante.Ativa || quantidade <= 0 || preco < 0 || desconto < 0)
            throw new ArgumentException("Confira variante ativa, quantidade, preço e desconto.");
        Id = Guid.NewGuid();
        ProdutoId = variante.ProdutoId;
        VarianteId = variante.Id;
        NomeProduto = variante.Produto.Nome;
        NomeVariante = variante.Identificacao;
        Quantidade = quantidade;
        PrecoUnitarioCentavos = preco;
        DescontoCentavos = desconto;
        SubtotalCentavos = CalcularSubtotal(quantidade, preco, desconto);
    }

    internal static long CalcularSubtotal(int quantidade, long preco, long desconto)
    {
        if (quantidade <= 0 || preco < 0 || desconto < 0) throw new ArgumentException("Confira o preço e o desconto do item.");
        var bruto = checked(preco * quantidade);
        if (desconto > bruto) throw new ArgumentException("O desconto excede o valor do item.");
        return bruto - desconto;
    }

    internal void Retirar() => Vigente = false;

    internal void CorrigirValores(int quantidade, long preco, long desconto)
    {
        SubtotalCentavos = CalcularSubtotal(quantidade, preco, desconto);
        Quantidade = quantidade;
        PrecoUnitarioCentavos = preco;
        DescontoCentavos = desconto;
    }
}

public sealed class RecebimentoVendaExterna
{
    public Guid Id { get; private set; }
    public Guid VendaId { get; private set; }
    public long ValorCentavos { get; private set; }
    public DateOnly Data { get; private set; }
    public MeioRecebimentoVendaExterna Meio { get; private set; }
    public Guid ResponsavelId { get; private set; }
    public Guid Chave { get; private set; }
    public DateTimeOffset RegistradoEmUtc { get; private set; }

    private RecebimentoVendaExterna() { }

    internal RecebimentoVendaExterna(Guid venda, long valor, DateOnly data, MeioRecebimentoVendaExterna meio,
        Guid autor, Guid chave, DateTimeOffset agora)
    {
        Id = Guid.NewGuid();
        VendaId = venda;
        ValorCentavos = valor;
        Data = data;
        Meio = meio;
        ResponsavelId = autor;
        Chave = chave;
        RegistradoEmUtc = agora;
    }
}

public sealed class BaixaVendaExterna
{
    public Guid MovimentoId { get; private set; }
    public Guid ItemId { get; private set; }
    public Guid LoteId { get; private set; }
    public int Quantidade { get; private set; }
    public Guid? RevisaoId { get; private set; }
    public int? Ordem { get; private set; }
    public Guid? MovimentoCancelamentoId { get; private set; }

    private BaixaVendaExterna() { }

    public BaixaVendaExterna(Guid item, MovimentoProdutoAcabado movimento, Guid? revisaoId = null, int? ordem = null)
    {
        MovimentoId = movimento.Id;
        RevisaoId = revisaoId;
        Ordem = ordem;
        ItemId = item;
        LoteId = movimento.LoteId;
        Quantidade = movimento.Quantidade;
    }

    public void VincularCancelamento(MovimentoProdutoAcabado movimento)
    {
        if (MovimentoCancelamentoId.HasValue || movimento.MovimentoOriginalId != MovimentoId)
            throw new InvalidOperationException("A compensação não corresponde à baixa original.");
        MovimentoCancelamentoId = movimento.Id;
    }
}
