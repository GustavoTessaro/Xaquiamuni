using Xaquiamuni.Dominio.Entidades;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Tests;

public sealed class VendaExternaTests
{
    [Theory]
    [InlineData(0, 8000, 8000)]
    [InlineData(6000, 8000, 2000)]
    [InlineData(10000, 12000, 2000)]
    [InlineData(6000, 6000, 0)]
    public void CorrigirRecalculaSaldoPreservandoRecebimentos(long recebido, long total, long saldo)
    {
        var variante = ProdutoVariante.Criar("Unidade", "UN", 8m, padrao: true);
        Produto.Criar("Sabonete", null, Categoria.Criar("Artesanais", null, 0), [variante]);
        var dia = new DateOnly(2026, 11, 20);
        var agora = new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);
        var autor = Guid.NewGuid();
        var venda = VendaExterna.Criar(CanalVendaExterna.Feira, null, dia, "Comprador", null,
            [new(variante, 2, 5000, 0)], autor, agora);
        if (recebido > 0)
            venda.Receber(recebido, dia, MeioRecebimentoVendaExterna.Pix, autor, Guid.NewGuid(), agora);
        var recebimentos = venda.Recebimentos.ToArray();
        var item = Assert.Single(venda.Itens);
        var versao = venda.Versao;
        var valores = new Dictionary<Guid, (long, long)> { [item.Id] = (total / 2 + 50, 100) };
        if (saldo > 0)
            Assert.Throws<ArgumentException>(() => venda.Corrigir(CanalVendaExterna.Feira, null, dia, null, null, valores));
        Assert.Throws<OverflowException>(() => venda.Corrigir(CanalVendaExterna.Feira, null, dia, "Comprador", null,
            new Dictionary<Guid, (long, long)> { [item.Id] = (long.MaxValue, 0) }));
        Assert.Equal(versao, venda.Versao);
        Assert.True(venda.Corrigir(CanalVendaExterna.Outro, "Evento", dia.AddDays(-1), "Comprador atualizado",
            dia.AddDays(2), valores));
        Assert.Equal((total, recebido, saldo), (venda.TotalCentavos, venda.RecebidoCentavos, venda.SaldoCentavos));
        Assert.Equal(recebimentos, venda.Recebimentos);
        Assert.Same(item, Assert.Single(venda.Itens));
        Assert.Equal(2, item.Quantidade);
        Assert.NotEqual(versao, venda.Versao);
    }

    [Fact]
    public void CalculaCentavosEProtegeRecebimentoECancelamento()
    {
        var variante = ProdutoVariante.Criar("Unidade", "UN", 8m, padrao: true);
        Produto.Criar("Sabonete", null, Categoria.Criar("Artesanais", null, 0), [variante]);
        var dia = new DateOnly(2026, 11, 20);
        var agora = new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);
        var autor = Guid.NewGuid();
        var venda = VendaExterna.Criar(CanalVendaExterna.Feira, null, dia, "Referência", dia.AddDays(7),
            [new(variante, 3, 899, 99)], autor, agora);
        Assert.Equal(2598, venda.TotalCentavos);
        Assert.Equal("Pendente", venda.SituacaoPagamento);
        venda.Receber(998, dia, MeioRecebimentoVendaExterna.Pix, autor, Guid.NewGuid(), agora);
        Assert.Equal("Parcial", venda.SituacaoPagamento);
        Assert.Equal(1600, venda.SaldoCentavos);
        Assert.Throws<InvalidOperationException>(() => venda.Receber(1601, dia,
            MeioRecebimentoVendaExterna.Dinheiro, autor, Guid.NewGuid(), agora));
        Assert.Throws<InvalidOperationException>(() => venda.Cancelar("Engano", autor, agora));
        venda.Receber(1600, dia, MeioRecebimentoVendaExterna.Dinheiro, autor, Guid.NewGuid(), agora);
        Assert.Equal("Paga", venda.SituacaoPagamento);
        Assert.Throws<OverflowException>(() => new ItemVendaExterna(variante, 2, long.MaxValue, 0));
        Assert.Throws<ArgumentException>(() => new ItemVendaExterna(variante, 1, 1, 2));
    }
}
