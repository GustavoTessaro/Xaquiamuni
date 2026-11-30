using System.Text.Json.Serialization;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Aplicacao.Estoque;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CriarVendaExternaInput(string Canal, string? DescricaoCanal, DateOnly DataVenda, string? Comprador,
    DateOnly? Vencimento, IReadOnlyList<ItemVendaExternaInput>? Itens, ReceberVendaExternaInput? RecebimentoInicial);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ItemVendaExternaInput(Guid ProdutoId, Guid VarianteId, int Quantidade,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long PrecoUnitarioCentavos,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long DescontoCentavos = 0);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ReceberVendaExternaInput(
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long ValorCentavos, DateOnly Data, string Meio);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CancelarVendaExternaInput(string? Motivo);

public sealed record ResumoVendaExterna(Guid Id, Guid Versao, DateOnly DataVenda, string Canal,
    string Situacao, string SituacaoPagamento, string TotalCentavos, string RecebidoCentavos, string SaldoCentavos)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Comprador { get; init; }
    public static ResumoVendaExterna De(VendaExterna v) => new(v.Id, v.Versao, v.DataVenda, v.Canal.ToString(),
        v.Situacao.ToString(), v.SituacaoPagamento, v.TotalCentavos.ToString(System.Globalization.CultureInfo.InvariantCulture),
        v.RecebidoCentavos.ToString(System.Globalization.CultureInfo.InvariantCulture),
        v.SaldoCentavos.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

public sealed record DetalheVendaExterna(ResumoVendaExterna Resumo, string? Comprador, string? DescricaoCanal,
    DateOnly? Vencimento, Guid ResponsavelId, DateTimeOffset CriadaEmUtc, Guid? CanceladaPorId,
    DateTimeOffset? CanceladaEmUtc, string? MotivoCancelamento, IReadOnlyList<ItemVendaExternaDetalhe> Itens,
    IReadOnlyList<RecebimentoVendaExternaDetalhe> Recebimentos, IReadOnlyList<BaixaVendaExternaDetalhe> Baixas)
{
    public bool TemCorrecoes { get; init; }
    public IReadOnlyList<ItemVendaExternaDetalhe> ItensHistoricos { get; init; } = [];
}
public sealed record ItemVendaExternaDetalhe(Guid Id, Guid ProdutoId, Guid VarianteId, string NomeProduto,
    string NomeVariante, int Quantidade,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long PrecoUnitarioCentavos,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long DescontoCentavos,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long SubtotalCentavos);
public sealed record RecebimentoVendaExternaDetalhe(Guid Id, DateOnly Data, string Meio,
    [property: JsonNumberHandling(JsonNumberHandling.WriteAsString | JsonNumberHandling.AllowReadingFromString)] long ValorCentavos,
    Guid ResponsavelId, DateTimeOffset RegistradoEmUtc);
public sealed record BaixaVendaExternaDetalhe(Guid ItemId, Guid LoteId, Guid MovimentoId, int Quantidade,
    Guid? MovimentoCancelamentoId);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CorrigirVendaExternaInput(DateOnly DataVenda, string Canal, string? DescricaoCanal,
    string? Comprador, DateOnly? Vencimento, string? Motivo, IReadOnlyList<CorrigirItemVendaExternaInput>? Itens,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<LinhaCorrigidaVendaExternaInput>? ItensCorrigidos = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record LinhaCorrigidaVendaExternaInput(Guid? Id, Guid? ProdutoId, Guid? VarianteId, int Quantidade,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? PrecoUnitarioCentavos,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? DescontoCentavos);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CorrigirItemVendaExternaInput(Guid Id,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? PrecoUnitarioCentavos,
    [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] long? DescontoCentavos);

public sealed record EstadoComercialVendaExterna(int Formato, DateOnly DataVenda, string Canal,
    string? DescricaoCanal, string? Comprador, DateOnly? Vencimento, string Situacao,
    string TotalCentavos, string RecebidoCentavos, string SaldoCentavos, IReadOnlyList<ItemVendaExternaDetalhe> Itens);

public sealed record RevisaoVendaExternaDto(Guid Id, int Numero, string Tipo, Guid VersaoAnterior, Guid VersaoResultante,
    string Motivo, Guid AutorId, DateTimeOffset RegistradaEmUtc, EstadoComercialVendaExterna Antes,
    EstadoComercialVendaExterna Depois)
{
    public IReadOnlyList<MovimentoRevisaoVendaExternaDto> Movimentos { get; init; } = [];
}
public sealed record MovimentoRevisaoVendaExternaDto(string Tipo, Guid MovimentoId, Guid ItemId,
    Guid LoteId, Guid BaixaOrigemId, int Quantidade);
public sealed record PaginaHistoricoVendaExterna(IReadOnlyList<RevisaoVendaExternaDto> Itens, bool TemMais);

public enum VendaExternaStatus { Sucesso, Repetida, Invalida, Conflito, Ausente, VersaoDesatualizada, EstoqueInelegivel }
public sealed record VendaExternaResultado(VendaExternaStatus Status, ResumoVendaExterna? Venda = null, string? Erro = null);

public interface IGerenciarVendasExternas
{
    Task<IReadOnlyList<ResumoVendaExterna>> ListarAsync(CanalVendaExterna? canal, SituacaoVendaExterna? situacao,
        string? pagamento, int pagina, CancellationToken ct);
    Task<DetalheVendaExterna?> ConsultarAsync(Guid id, CancellationToken ct);
    Task<ResumoVendaExterna?> ConsultarTentativaAsync(Guid autor, Guid chave, string operacao, CancellationToken ct);
    Task<VendaExternaResultado> CriarAsync(CriarVendaExternaInput input, Guid autor, Guid chave, CancellationToken ct);
    Task<PaginaHistoricoVendaExterna?> ConsultarHistoricoAsync(Guid id, int pagina, CancellationToken ct);
    Task<VendaExternaResultado> CorrigirAsync(Guid id, CorrigirVendaExternaInput input, Guid autor, Guid chave,
        Guid versao, CancellationToken ct);
    Task<VendaExternaResultado> ReceberAsync(Guid id, ReceberVendaExternaInput input, Guid autor, Guid chave, CancellationToken ct, Guid versao);
    Task<VendaExternaResultado> CancelarAsync(Guid id, CancelarVendaExternaInput input, Guid autor, Guid chave, CancellationToken ct, Guid versao);
}
