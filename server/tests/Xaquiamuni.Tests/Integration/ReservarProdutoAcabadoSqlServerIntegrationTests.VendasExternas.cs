using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xaquiamuni.Aplicacao.Estoque;
using Xaquiamuni.Aplicacao.Financeiro;
using Xaquiamuni.Aplicacao.Pedidos;
using Xaquiamuni.Dominio.Entidades;
using Xaquiamuni.Dominio.Estoque;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Tests.Integration;

public sealed partial class ReservarProdutoAcabadoSqlServerIntegrationTests
{
    private const string VendasUrl = "/api/admin/vendas-externas";

    [SqlServerIntegrationFact]
    public async Task VendasExternas_CorrecaoFinanceiraSubstituiEInvalidaSemSimularDevolucao()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora.AddMinutes(1) };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2);
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        var csrf = await CsrfPedidosAsync(admin);
        using var criada = await EnviarVendaAsync(admin, VendasUrl, NovaVenda([new(produto.Id, variante.Id, 1, 10000)]) with
        { DataVenda = Hoje.AddMonths(-1), RecebimentoInicial = new(4000, Hoje.AddMonths(-1), "Pix") }, Guid.NewGuid(), csrf);
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var venda = (await criada.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        var rota = $"{VendasUrl}/{venda.Id:D}";
        async Task<DetalheVendaExterna> Detalhe() => (await admin.GetFromJsonAsync<DetalheVendaExterna>(rota))!;
        var original = Assert.Single((await Detalhe()).Recebimentos).Id;
        var caminho = $"{rota}/recebimentos/{original:D}/corrigir";
        var ajuste = new CorrigirRecebimentoExternoInput(5000, Hoje, "Dinheiro", "Valor e data corretos", true, true);
        using var semPeriodo = await EnviarVendaAsync(admin, caminho, ajuste with { ConfirmaPeriodo = false },
            Guid.NewGuid(), csrf, venda.Versao);
        Assert.Equal(HttpStatusCode.BadRequest, semPeriodo.StatusCode);
        var chave = Guid.NewGuid();
        using var primeiro = await EnviarVendaAsync(admin, caminho, ajuste, chave, csrf, venda.Versao);
        Assert.True(primeiro.IsSuccessStatusCode, await primeiro.Content.ReadAsStringAsync());
        var corrigida = (await primeiro.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        var substituto = Assert.Single((await Detalhe()).Recebimentos, x => !x.Invalidado);
        Assert.Equal(5000, substituto.ValorCentavos);
        using var segundo = await EnviarVendaAsync(admin, $"{rota}/recebimentos/{substituto.Id:D}/corrigir",
            ajuste with { ValorCentavos = 4500 }, Guid.NewGuid(), csrf, corrigida.Versao);
        Assert.Equal(HttpStatusCode.OK, segundo.StatusCode);
        var corrente = (await segundo.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        using var replay = await EnviarVendaAsync(admin, caminho, ajuste, chave, csrf, venda.Versao);
        Assert.Equal(corrigida, await replay.Content.ReadFromJsonAsync<ResumoVendaExterna>());
        var caixa = (await admin.GetFromJsonAsync<PaginaMovimentacoesFinanceiras>(
            "/api/admin/financeiro/movimentacoes?origem=VendaExterna"))!.Itens;
        var unico = Assert.Single(caixa);
        Assert.Equal(("Entrada", "4500", Hoje, "Dinheiro"), (unico.Tipo, unico.ValorCentavos, unico.Data, unico.Meio));
        var valido = Assert.Single((await Detalhe()).Recebimentos, x => !x.Invalidado);
        using var invalida = await EnviarVendaAsync(admin, $"{rota}/recebimentos/{valido.Id:D}/invalidar",
            new InvalidarRecebimentoExternoInput("Registro duplicado", true), Guid.NewGuid(), csrf, corrente.Versao);
        Assert.Equal(HttpStatusCode.OK, invalida.StatusCode);
        var apos = (await invalida.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        using var cancelar = await EnviarVendaAsync(admin, rota + "/cancelar",
            new CancelarVendaExternaInput("Venda duplicada", "RegistroIncorreto"), Guid.NewGuid(), csrf, apos.Versao);
        Assert.Equal(HttpStatusCode.OK, cancelar.StatusCode);
        var detalhe = await Detalhe();
        Assert.Equal(3, detalhe.Recebimentos.Count);
        Assert.All(detalhe.Recebimentos, r => Assert.True(r.Invalidado));
        Assert.Empty(detalhe.Devolucoes);
        Assert.Empty((await admin.GetFromJsonAsync<PaginaMovimentacoesFinanceiras>(
            "/api/admin/financeiro/movimentacoes?origem=VendaExterna"))!.Itens);
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_DevolucoesConciliamCaixaObrigacaoECancelamento()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora.AddMinutes(1) };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2);
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        var csrf = await CsrfPedidosAsync(admin);
        using var criada = await EnviarVendaAsync(admin, VendasUrl, NovaVenda([new(produto.Id, variante.Id, 1, 10000)]) with
        { RecebimentoInicial = new(10000, Hoje, "Pix") }, Guid.NewGuid(), csrf);
        var venda = (await criada.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        var rota = $"{VendasUrl}/{venda.Id:D}";
        async Task<DetalheVendaExterna> Detalhe() => (await admin.GetFromJsonAsync<DetalheVendaExterna>(rota))!;
        async Task Conferir(string deve, string devolvido, long caixa, int fisico)
        {
            var detalhe = await Detalhe();
            Assert.Equal(("10000", devolvido, "0", deve), (detalhe.Financeiro!.RecebidoCentavos, detalhe.Financeiro.DevolvidoCentavos,
                detalhe.Financeiro.AReceberCentavos, detalhe.Financeiro.ADevolverCentavos));
            var pendencias = (await admin.GetFromJsonAsync<PaginaDevolucoesPendentes>(VendasUrl + "/devolucoes-pendentes"))!;
            if (deve == "0") Assert.Empty(pendencias.Itens);
            else Assert.Equal(deve, Assert.Single(pendencias.Itens).ValorCentavos);
            var movimentos = (await admin.GetFromJsonAsync<PaginaMovimentacoesFinanceiras>(
                "/api/admin/financeiro/movimentacoes?origem=VendaExterna"))!.Itens;
            Assert.Equal(caixa, movimentos.Sum(x => long.Parse(x.ValorCentavos) * (x.Tipo == "Entrada" ? 1 : -1)));
            Assert.Equal(fisico, (await db.SaldosProdutoAcabado.AsNoTracking().SingleAsync()).QuantidadeVendavel);
        }
        async Task Gravar(string caminho, object corpo, HttpMethod? metodo = null)
        {
            using var r = await EnviarVendaAsync(admin, rota + caminho, corpo, Guid.NewGuid(), csrf, venda.Versao, metodo);
            Assert.True(r.IsSuccessStatusCode, await r.Content.ReadAsStringAsync());
            venda = (await r.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        }
        var item = Assert.Single((await Detalhe()).Itens);
        var correcao = new CorrigirVendaExternaInput(Hoje, "Feira", null, "Comprador de teste", null,
            "Valor correto da venda", [new(item.Id, 8000, 0)], ConfirmaObrigacao: true);
        await Gravar("", correcao, HttpMethod.Patch);
        await Conferir("2000", "0", 10000, 1);
        using var outraSessao = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        var csrfOutraSessao = await CsrfPedidosAsync(outraSessao);
        var primeiroEstorno = new DevolverVendaExternaInput(1000, Hoje, "Pix", "Devolução parcial", true, null, null);
        var tentativas = await Task.WhenAll(
            EnviarVendaAsync(admin, rota + "/devolucoes", primeiroEstorno, Guid.NewGuid(), csrf, venda.Versao),
            EnviarVendaAsync(outraSessao, rota + "/devolucoes", primeiroEstorno, Guid.NewGuid(), csrfOutraSessao, venda.Versao));
        using var devolucaoAceita = Assert.Single(tentativas, r => r.StatusCode == HttpStatusCode.OK);
        using var devolucaoRecusada = Assert.Single(tentativas, r => r.StatusCode == HttpStatusCode.Conflict);
        venda = (await devolucaoAceita.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        await Conferir("1000", "1000", 9000, 1);
        await Gravar("/devolucoes", new DevolverVendaExternaInput(1000, Hoje, "Pix", "Restante", true, null, null));
        await Conferir("0", "2000", 8000, 1);
        using var semRetorno = await EnviarVendaAsync(admin, rota + "/cancelar",
            new CancelarVendaExternaInput("Cancelamento", "VendaReal", false, true), Guid.NewGuid(), csrf, venda.Versao);
        Assert.Equal(HttpStatusCode.Conflict, semRetorno.StatusCode);
        await Gravar("/cancelar", new CancelarVendaExternaInput("Produtos retornaram", "VendaReal", true, true));
        await Conferir("8000", "2000", 8000, 2);
        await Gravar("/devolucoes", new DevolverVendaExternaInput(8000, Hoje, "Pix", "Restante após retorno", true, null, null));
        await Conferir("0", "10000", 0, 2);
        Assert.Equal("Cancelada", venda.Situacao);
        Assert.Single((await Detalhe()).Recebimentos);
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_MigrationMantemHistoricoComercialRecebimentoELegadoCancelado()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync();
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, alternativa) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2, Hoje.AddDays(15));
        await EntrarAsync(db, variante.Id, 2, Hoje.AddDays(17));
        await EntrarAsync(db, alternativa.Id, 1, Hoje.AddDays(15));
        var repo = Repositorio(db);
        var chaveCriacao = Guid.NewGuid();
        var comando = NovaVenda([new(produto.Id, variante.Id, 3, 1000)]) with
        {
            RecebimentoInicial = new(1000, Hoje, "Pix"),
        };
        var criada = (await repo.CriarAsync(comando, Responsavel, chaveCriacao, default)).Venda!;
        var original = (await repo.ConsultarAsync(criada.Id, default))!;
        Assert.Equal(2, original.Baixas.Count);
        var item = Assert.Single(original.Itens);
        var edicao = new CorrigirVendaExternaInput(Hoje, "Feira", null, "Nome atualizado", null,
            "Correção anterior", [new(item.Id, 1100, 0)]);
        var chaveEdicao = Guid.NewGuid();
        var corrigida = (await repo.CorrigirAsync(criada.Id, edicao, Responsavel, chaveEdicao, criada.Versao, default)).Venda!;
        var cancelavel = (await repo.CriarAsync(NovaVenda([new(produto.Id, alternativa.Id, 1, 1000)]),
            Responsavel, Guid.NewGuid(), default)).Venda!;
        Assert.Equal(VendaExternaStatus.Sucesso, (await repo.CancelarAsync(cancelavel.Id, new("Registro anterior"),
            Responsavel, Guid.NewGuid(), default, cancelavel.Versao)).Status);
        var canceladaAntes = (await repo.ConsultarAsync(cancelavel.Id, default))!;

        await db.GetService<IMigrator>().MigrateAsync("20261129063632_RegistrarRevisoesVendaExterna");
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE RevisoesVendaExterna SET Antes = REPLACE(Antes, '"Formato":3', '"Formato":1'),
                Depois = REPLACE(Depois, '"Formato":3', '"Formato":1')
            WHERE VendaId = {criada.Id} OR VendaId = {cancelavel.Id}
            """);
        await db.Database.MigrateAsync();
        var historico = Assert.Single((await repo.ConsultarHistoricoAsync(criada.Id, 1, default))!.Itens);
        Assert.Equal(1, historico.Antes.Formato);
        Assert.Empty(historico.Movimentos);
        var depois = (await repo.ConsultarAsync(criada.Id, default))!;
        Assert.Equal(original.Baixas, depois.Baixas);
        Assert.Equal(original.Recebimentos, depois.Recebimentos);
        Assert.Equal(corrigida, depois.Resumo);
        Assert.Equal(corrigida, (await repo.CorrigirAsync(criada.Id, edicao, Responsavel, chaveEdicao, criada.Versao, default)).Venda);
        Assert.Equal(criada, (await repo.CriarAsync(comando, Responsavel, chaveCriacao, default)).Venda);
        Assert.Equal(canceladaAntes.Baixas, (await repo.ConsultarAsync(cancelavel.Id, default))!.Baixas);
        Assert.Empty(Assert.Single((await repo.ConsultarHistoricoAsync(cancelavel.Id, 1, default))!.Itens).Movimentos);
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_DiferencaRespeitaReservaDoSiteERecusaMovimentoExterno()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora.AddMinutes(1) };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        var lote = (await EntrarAsync(db, variante.Id, 4)).Lote!;
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        var token = await CsrfPedidosAsync(admin);
        using var criacao = await EnviarVendaAsync(admin, VendasUrl,
            NovaVenda([new(produto.Id, variante.Id, 2, 1000)]), Guid.NewGuid(), token);
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var venda = (await criacao.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        var url = $"{VendasUrl}/{venda.Id:D}";
        var detalhe = (await admin.GetFromJsonAsync<DetalheVendaExterna>(url))!;
        var item = Assert.Single(detalhe.Itens);
        await using var outraConexao = banco.CreateVerificationContext();
        var reserva = await CasoDeUso(outraConexao).ExecuteAsync(new(Guid.NewGuid(), variante.Id, 1));
        Assert.Equal(ReservarProdutoAcabadoStatus.Sucesso, reserva.Status);
        CorrigirVendaExternaInput Editar(int quantidade) => new(Hoje, "Feira", null, "Comprador de teste", null,
            "Conferência de quantidade", null, [new(item.Id, null, null, quantidade, 1000, 0)]);
        using var quandoReservado = await EnviarVendaAsync(admin, url, Editar(4), Guid.NewGuid(), token,
            venda.Versao, HttpMethod.Patch);
        Assert.Equal(HttpStatusCode.Conflict, quandoReservado.StatusCode);
        var reservada = Assert.Single(await db.ReservasProdutoAcabado.AsNoTracking().ToListAsync());
        Assert.Equal((lote.Id, 1), (reservada.LoteId, reservada.Quantidade));
        using var valido = await EnviarVendaAsync(admin, url, Editar(3), Guid.NewGuid(), token, venda.Versao, HttpMethod.Patch);
        Assert.Equal(HttpStatusCode.OK, valido.StatusCode);
        var corrigida = (await valido.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        Assert.Equal(1, (await db.SaldosProdutoAcabado.AsNoTracking().SingleAsync()).QuantidadeVendavel);
        Assert.Equal(reservada.Id, (await db.ReservasProdutoAcabado.AsNoTracking().SingleAsync()).Id);

        var repoOperacaoExterna = new EfEstoqueProdutoAcabadoRepository(outraConexao, TimeProvider.System, new CalendarioFixo());
        var entrada = await repoOperacaoExterna.RegistrarEntradaAsync(new(
            variante.Id, Responsavel, TipoMovimentoProdutoAcabado.EntradaManual, 1, CondicaoEstoqueProdutoAcabado.Vendavel,
            "Entrada independente", Guid.NewGuid().ToString("N"), LoteId: lote.Id));
        Assert.True(entrada.Sucesso, entrada.Erro);
        using var externa = await EnviarVendaAsync(admin, url, Editar(2), Guid.NewGuid(), token,
            corrigida.Versao, HttpMethod.Patch);
        Assert.Equal(HttpStatusCode.Conflict, externa.StatusCode);
        Assert.Single((await admin.GetFromJsonAsync<PaginaHistoricoVendaExterna>(url + "/historico"))!.Itens);
        Assert.Equal(2, (await db.SaldosProdutoAcabado.AsNoTracking().SingleAsync()).QuantidadeVendavel);
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_DiferencasSucessivasPreservamFefoELiquidamApenasBaixasDaVenda()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora.AddMinutes(1) };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, alternativa) = await CriarProdutoCompravelAsync(db);
        var cedo = (await EntrarAsync(db, variante.Id, 4, Hoje.AddDays(5))).Lote!;
        var tarde = (await EntrarAsync(db, variante.Id, 8, Hoje.AddDays(7))).Lote!;
        await EntrarAsync(db, alternativa.Id, 2);
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        var token = await CsrfPedidosAsync(admin);
        using var criacao = await EnviarVendaAsync(admin, VendasUrl,
            NovaVenda([new(produto.Id, variante.Id, 10, 1000)]), Guid.NewGuid(), token);
        Assert.Equal(HttpStatusCode.Created, criacao.StatusCode);
        var atual = (await criacao.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        var url = $"{VendasUrl}/{atual.Id:D}";
        var detalhe = (await admin.GetFromJsonAsync<DetalheVendaExterna>(url))!;
        var item = Assert.Single(detalhe.Itens);
        var chavePrimeira = Guid.NewGuid();
        var versaoInicial = atual.Versao;

        async Task Conferir(int saldoCedo, int saldoTarde, int saldoAlternativa, string pendente, int numero)
        {
            var saldos = await db.SaldosProdutoAcabado.AsNoTracking().ToDictionaryAsync(s => s.LoteId, s => s.QuantidadeVendavel);
            Assert.Equal(saldoCedo, saldos[cedo.Id]);
            Assert.Equal(saldoTarde, saldos[tarde.Id]);
            Assert.Equal(saldoAlternativa, await db.SaldosProdutoAcabado.AsNoTracking()
                .Where(s => s.ProdutoVarianteId == alternativa.Id).SumAsync(s => s.QuantidadeVendavel));
            Assert.Empty(await db.ReservasProdutoAcabado.AsNoTracking().ToListAsync());
            var historico = (await admin.GetFromJsonAsync<PaginaHistoricoVendaExterna>(url + "/historico"))!;
            Assert.Equal(numero, historico.Itens.Count);
            var caixa = (await admin.GetFromJsonAsync<PaginaMovimentacoesFinanceiras>(
                "/api/admin/financeiro/movimentacoes?origem=VendaExterna"))!;
            Assert.Empty(caixa.Itens);
            var contas = (await admin.GetFromJsonAsync<PaginaContasEmAberto>(
                "/api/admin/financeiro/contas-em-aberto?origem=VendaExterna"))!;
            if (pendente == "0") Assert.Empty(contas.Itens);
            else Assert.Equal(pendente, Assert.Single(contas.Itens).ValorPendenteCentavos);
        }

        CorrigirVendaExternaInput Correcao(params LinhaCorrigidaVendaExternaInput[] itens) =>
            new(Hoje, "Feira", null, "Comprador de teste", null, "Correção de itens", null, itens);
        async Task Editar(CorrigirVendaExternaInput correcao, Guid? chave = null)
        {
            using var resposta = await EnviarVendaAsync(admin, url, correcao, chave ?? Guid.NewGuid(),
                token, atual.Versao, HttpMethod.Patch);
            Assert.True(resposta.IsSuccessStatusCode, await resposta.Content.ReadAsStringAsync());
            var nova = (await resposta.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
            Assert.NotEqual(atual.Versao, nova.Versao);
            atual = nova;
        }
        LinhaCorrigidaVendaExternaInput Manter(int qtd, long preco = 1000) => new(item.Id, null, null, qtd, preco, 0);
        await Conferir(0, 2, 2, "10000", 0);
        var primeira = Correcao(Manter(7));
        await Editar(primeira, chavePrimeira);
        var resumoPrimeira = atual;
        await Conferir(0, 5, 2, "7000", 1);
        await Editar(Correcao(Manter(9)));
        await Conferir(0, 3, 2, "9000", 2);
        await Editar(Correcao(Manter(4, 900), new(null, produto.Id, alternativa.Id, 1, 1200, 0)));
        await Conferir(0, 8, 1, "4800", 3);
        using var replay = await EnviarVendaAsync(admin, url, primeira, chavePrimeira, token, versaoInicial, HttpMethod.Patch);
        Assert.Equal(resumoPrimeira, await replay.Content.ReadFromJsonAsync<ResumoVendaExterna>());

        var comAlternativa = (await admin.GetFromJsonAsync<DetalheVendaExterna>(url))!;
        var outro = Assert.Single(comAlternativa.Itens, i => i.VarianteId == alternativa.Id);
        using var falha = await EnviarVendaAsync(admin, url, Correcao(new LinhaCorrigidaVendaExternaInput(outro.Id, null, null, 3, 1200, 0)),
            Guid.NewGuid(), token, atual.Versao, HttpMethod.Patch);
        Assert.Equal(HttpStatusCode.Conflict, falha.StatusCode);
        await Conferir(0, 8, 1, "4800", 3);
        await Editar(Correcao(new LinhaCorrigidaVendaExternaInput(outro.Id, null, null, 1, 1200, 0)));
        await Conferir(4, 8, 1, "1200", 4);
        await Editar(Correcao(new LinhaCorrigidaVendaExternaInput(outro.Id, null, null, 1, 1200, 0), new(null, produto.Id, variante.Id, 2, 900, 0)));
        await Conferir(2, 8, 1, "3000", 5);
        var reintroduzida = (await admin.GetFromJsonAsync<DetalheVendaExterna>(url))!;
        Assert.NotEqual(item.Id, Assert.Single(reintroduzida.Itens, i => i.VarianteId == variante.Id).Id);
        Assert.Equal(item.Id, Assert.Single(reintroduzida.ItensHistoricos).Id);
        using var cancelada = await EnviarVendaAsync(admin, url + "/cancelar", new CancelarVendaExternaInput("Registro incorreto"),
            Guid.NewGuid(), token, atual.Versao);
        Assert.Equal(HttpStatusCode.OK, cancelada.StatusCode);
        await Conferir(4, 8, 2, "0", 6);
        var revisoes = (await admin.GetFromJsonAsync<PaginaHistoricoVendaExterna>(url + "/historico"))!.Itens;
        Assert.Equal(tarde.Id, Assert.Single(revisoes.Single(r => r.Numero == 1).Movimentos).LoteId);
        Assert.Equal(tarde.Id, Assert.Single(revisoes.Single(r => r.Numero == 2).Movimentos).LoteId);
        Assert.Equal(15, revisoes.Sum(r => r.Movimentos.Where(m => m.Tipo == "Recomposicao").Sum(m => m.Quantidade)));
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_MigrationPreservaVendaLegadaEBaixaERegistraCancelamento()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync();
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2);
        var repo = Repositorio(db);
        var chave = Guid.NewGuid();
        var comando = NovaVenda([new(produto.Id, variante.Id, 1, 1000)]);
        var original = (await repo.CriarAsync(comando, Responsavel, chave, default)).Venda!;
        var itemAntes = await db.Set<ItemVendaExterna>().AsNoTracking().SingleAsync();
        var baixaAntes = await db.Set<BaixaVendaExterna>().AsNoTracking().SingleAsync();
        await db.GetService<IMigrator>().MigrateAsync("20261125170254_PreservarHistoricoPix");
        await db.Database.MigrateAsync();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Empty((await repo.ConsultarHistoricoAsync(original.Id, 1, default))!.Itens);
        var preservada = (await repo.ConsultarAsync(original.Id, default))!;
        Assert.Equal(original, preservada.Resumo);
        Assert.Equal(itemAntes.Id, Assert.Single(preservada.Itens).Id);
        Assert.Equal(baixaAntes.MovimentoId, Assert.Single(preservada.Baixas).MovimentoId);
        Assert.Equal(original, (await repo.CriarAsync(comando, Responsavel, chave, default)).Venda);
        Assert.Equal(VendaExternaStatus.Sucesso, (await repo.CancelarAsync(original.Id, new("Registro incorreto"),
            Responsavel, Guid.NewGuid(), default, original.Versao)).Status);
        var revisao = Assert.Single((await repo.ConsultarHistoricoAsync(original.Id, 1, default))!.Itens);
        Assert.Equal(("Cancelamento", "Registrada", "Cancelada"), (revisao.Tipo, revisao.Antes.Situacao, revisao.Depois.Situacao));
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_ConcorrenciaEDesfazRevisaoNaoConfirmada()
    {
        var falha = new FalharRevisaoDepoisDeSalvar();
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: falha);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 4);
        var repo = Repositorio(db);
        foreach (var operacao in new[] { "editar", "receber", "cancelar" })
        {
            var venda = (await repo.CriarAsync(NovaVenda([new(produto.Id, variante.Id, 1, 1000)]), Responsavel, Guid.NewGuid(), default)).Venda!;
            var antes = (await repo.ConsultarAsync(venda.Id, default))!;
            var edicao = new CorrigirVendaExternaInput(Hoje, "Feira", null, "Conferido", null, "Revisão manual",
                [new(Assert.Single(antes.Itens).Id, 1200, 0)]);
            await using var outro = banco.CreateVerificationContext();
            var outroRepo = Repositorio(outro);
            async Task<VendaExternaResultado> Concorrente() => operacao switch
            {
                "receber" => await outroRepo.ReceberAsync(venda.Id, new(500, Hoje, "Pix"), Responsavel, Guid.NewGuid(), default, venda.Versao),
                "cancelar" => await outroRepo.CancelarAsync(venda.Id, new("Registro indevido"), Responsavel, Guid.NewGuid(), default, venda.Versao),
                _ => await outroRepo.CorrigirAsync(venda.Id, edicao with { Comprador = "Outro" }, Responsavel, Guid.NewGuid(), venda.Versao, default),
            };
            var resultados = await Task.WhenAll(Concorrente(),
                repo.CorrigirAsync(venda.Id, edicao, Responsavel, Guid.NewGuid(), venda.Versao, default));
            Assert.Single(resultados, r => r.Status == VendaExternaStatus.Sucesso);
            Assert.Single(resultados, r => r.Status == VendaExternaStatus.VersaoDesatualizada);
        }
        var ultima = (await repo.CriarAsync(NovaVenda([new(produto.Id, variante.Id, 1, 1000)]), Responsavel, Guid.NewGuid(), default)).Venda!;
        var detalhe = (await repo.ConsultarAsync(ultima.Id, default))!;
        var correcao = new CorrigirVendaExternaInput(Hoje, "Feira", null, "Novo comprador", null, "Teste de rollback",
            [new(Assert.Single(detalhe.Itens).Id, 800, 0)]);
        var chave = Guid.NewGuid();
        var repoComFalha = Repositorio(banco.Services.GetRequiredService<XaquiamuniDbContext>());
        falha.Ativa = true;
        Assert.Equal(VendaExternaStatus.Conflito, (await repoComFalha.CorrigirAsync(ultima.Id, correcao,
            Responsavel, chave, ultima.Versao, default)).Status);
        Assert.Null(await repo.ConsultarTentativaAsync(Responsavel, chave, "editar", default));
        Assert.Empty((await repo.ConsultarHistoricoAsync(ultima.Id, 1, default))!.Itens);
        Assert.Equal(detalhe.Resumo, (await repo.ConsultarAsync(ultima.Id, default))!.Resumo);
    }

    private sealed class FalharRevisaoDepoisDeSalvar : SaveChangesInterceptor
    {
        public bool Ativa { get; set; }
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default) =>
            Ativa ? throw new InvalidOperationException("Falha sintética antes do commit") : ValueTask.FromResult(result);
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_CorrigeComHistoricoSemAlterarEstoqueOuRecebimentos()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2);
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        using var cliente = ClienteHttpPedidos(factory, Guid.NewGuid());
        var token = await CsrfPedidosAsync(admin);
        var dados = NovaVenda([new(produto.Id, variante.Id, 1, 10000)]) with { RecebimentoInicial = new(6000, Hoje, "Pix") };
        using var criada = await EnviarVendaAsync(admin, VendasUrl, dados, Guid.NewGuid(), token);
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var venda = (await criada.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        var url = $"{VendasUrl}/{venda.Id:D}";
        var antes = (await admin.GetFromJsonAsync<DetalheVendaExterna>(url))!;
        var item = Assert.Single(antes.Itens);
        const string financeiro = "/api/admin/financeiro";
        var caixaAntes = Assert.Single((await admin.GetFromJsonAsync<PaginaMovimentacoesFinanceiras>(
            financeiro + "/movimentacoes?origem=VendaExterna"))!.Itens);
        var correcao = new CorrigirVendaExternaInput(Hoje.AddDays(-1), "Outro", "Encomenda", "Comprador corrigido",
            Hoje.AddDays(3), "Conferência da venda", [new(item.Id, 8500, 500)]);
        Task<HttpResponseMessage> Editar(object corpo, Guid chave, Guid? versao, HttpClient? http = null, string? csrf = null) =>
            EnviarVendaAsync(http ?? admin, url, corpo, chave, csrf ?? token, versao, HttpMethod.Patch);
        using var negada = await Editar(correcao, Guid.NewGuid(), venda.Versao, cliente);
        Assert.Equal(HttpStatusCode.Forbidden, negada.StatusCode);
        using var semCsrf = await EnviarVendaAsync(admin, url, correcao, Guid.NewGuid(), versao: venda.Versao, metodo: HttpMethod.Patch);
        Assert.Equal(HttpStatusCode.BadRequest, semCsrf.StatusCode);
        using var semVersao = await Editar(correcao, Guid.NewGuid(), null);
        Assert.Equal(HttpStatusCode.BadRequest, semVersao.StatusCode);
        using var foraEscopo = await Editar(new { correcao.DataVenda, correcao.Canal, correcao.Motivo,
            Itens = new[] { new { item.Id, Quantidade = 2, PrecoUnitarioCentavos = 8000, DescontoCentavos = 0 } } },
            Guid.NewGuid(), venda.Versao);
        Assert.Equal(HttpStatusCode.BadRequest, foraEscopo.StatusCode);
        using var abaixo = await Editar(correcao with { Itens = [new(item.Id, 5999, 0)] }, Guid.NewGuid(), venda.Versao);
        Assert.Equal(HttpStatusCode.BadRequest, abaixo.StatusCode);
        using var dataInvalida = await Editar(correcao with { DataVenda = Hoje.AddDays(1) }, Guid.NewGuid(), venda.Versao);
        Assert.Equal(HttpStatusCode.BadRequest, dataInvalida.StatusCode);
        using var semMotivo = await Editar(correcao with { Motivo = " " }, Guid.NewGuid(), venda.Versao);
        Assert.Equal(HttpStatusCode.BadRequest, semMotivo.StatusCode);

        var chave = Guid.NewGuid();
        using var resposta = await Editar(correcao, chave, venda.Versao);
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corrigida = (await resposta.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        Assert.Equal(("8000", "6000", "2000"), (corrigida.TotalCentavos, corrigida.RecebidoCentavos, corrigida.SaldoCentavos));
        var conta = Assert.Single((await admin.GetFromJsonAsync<PaginaContasEmAberto>(
            financeiro + "/contas-em-aberto?origem=VendaExterna"))!.Itens);
        Assert.Equal((venda.Id, "2000", correcao.Vencimento), (conta.Id, conta.ValorPendenteCentavos, conta.Vencimento));
        Assert.Equal(caixaAntes, Assert.Single((await admin.GetFromJsonAsync<PaginaMovimentacoesFinanceiras>(
            financeiro + "/movimentacoes?origem=VendaExterna"))!.Itens));
        using var desatualizada = await Editar(correcao, Guid.NewGuid(), venda.Versao);
        Assert.Equal(HttpStatusCode.Conflict, desatualizada.StatusCode);
        using var semDiferenca = await Editar(correcao, Guid.NewGuid(), corrigida.Versao);
        Assert.Equal(corrigida, await semDiferenca.Content.ReadFromJsonAsync<ResumoVendaExterna>());
        using var posterior = await Editar(correcao with { Itens = [new(item.Id, 6000, 0)] }, Guid.NewGuid(), corrigida.Versao);
        Assert.Equal(HttpStatusCode.OK, posterior.StatusCode);
        Assert.Equal("Paga", (await posterior.Content.ReadFromJsonAsync<ResumoVendaExterna>())!.SituacaoPagamento);
        using var replay = await Editar(correcao, chave, venda.Versao);
        Assert.Equal(corrigida, await replay.Content.ReadFromJsonAsync<ResumoVendaExterna>());
        Assert.Equal(corrigida, await admin.GetFromJsonAsync<ResumoVendaExterna>($"{VendasUrl}/tentativas/{chave:D}?operacao=editar"));
        using var divergente = await Editar(correcao with { Comprador = "Outro" }, chave, venda.Versao);
        Assert.Equal(HttpStatusCode.Conflict, divergente.StatusCode);
        var fim = (await admin.GetFromJsonAsync<DetalheVendaExterna>(url))!;
        Assert.Equal(item.Id, Assert.Single(fim.Itens).Id);
        Assert.Equal(antes.Baixas, fim.Baixas);
        Assert.Equal(antes.Recebimentos, fim.Recebimentos);
        var historico = (await admin.GetFromJsonAsync<PaginaHistoricoVendaExterna>(url + "/historico"))!;
        Assert.Equal(new[] { 2, 1 }, historico.Itens.Select(r => r.Numero));
        Assert.Equal("10000", historico.Itens[1].Antes.TotalCentavos);
        Assert.Equal("8000", historico.Itens[1].Depois.TotalCentavos);
        Assert.Empty((await admin.GetFromJsonAsync<PaginaHistoricoVendaExterna>(url + "/historico?pagina=2"))!.Itens);
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_ApiValidaAcessoFefoAtomicidadeEReplay()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, alternativa) = await CriarProdutoCompravelAsync(db);
        var outraVariante = ProdutoVariante.Criar("Unidade", "UN", 8m, padrao: true);
        var outroProduto = Produto.Criar("Vela", null, Categoria.Criar("Velas", null, 1), [outraVariante]);
        db.Produtos.Add(outroProduto);
        await db.SaveChangesAsync();
        var maisTarde = (await EntrarAsync(db, variante.Id, 2, Hoje.AddDays(5))).Lote!;
        var maisCedo = (await EntrarAsync(db, variante.Id, 1, Hoje.AddDays(2))).Lote!;
        await EntrarAsync(db, outraVariante.Id, 1);
        await EntrarAsync(db, alternativa.Id, 1, Hoje.AddDays(-1));
        await EntrarAsync(db, alternativa.Id, 1, condicao: CondicaoEstoqueProdutoAcabado.Quarentena);
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        using var outro = ClienteHttpPedidos(factory, Guid.NewGuid(), XaquiamuniRoles.Administrador);
        using var anonimo = ClienteHttpPedidos(factory);
        using var cliente = ClienteHttpPedidos(factory, Guid.NewGuid());
        var token = await CsrfPedidosAsync(admin);
        var chave = Guid.NewGuid();
        var itens = new[] { new ItemVendaExternaInput(produto.Id, variante.Id, 2, 900, 100),
            new ItemVendaExternaInput(outroProduto.Id, outraVariante.Id, 1, 800) };
        var comando = NovaVenda(itens);
        using var anonim = await EnviarVendaAsync(anonimo, VendasUrl, comando, chave);
        using var proibida = await EnviarVendaAsync(cliente, VendasUrl, comando, chave);
        using var semCsrf = await EnviarVendaAsync(admin, VendasUrl, comando, chave);
        Assert.Equal(HttpStatusCode.Unauthorized, anonim.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, proibida.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, semCsrf.StatusCode);

        using var insuficiente = await EnviarVendaAsync(admin, VendasUrl, comando with
        {
            Itens = itens.OrderBy(i => i.VarianteId).Select((i, n) => n == 1 ? i with { Quantidade = 20 } : i).ToArray(),
        }, chave, token);
        Assert.Equal(HttpStatusCode.Conflict, insuficiente.StatusCode);
        using var inelegivel = await EnviarVendaAsync(admin, VendasUrl, NovaVenda([new(produto.Id, alternativa.Id, 1, 800)]), chave, token);
        Assert.Equal(HttpStatusCode.Conflict, inelegivel.StatusCode);
        Assert.Empty(await db.Set<VendaExterna>().ToListAsync());
        Assert.Empty(await db.Set<BaixaVendaExterna>().ToListAsync());
        Assert.Equal(5, await db.MovimentosProdutoAcabado.CountAsync());

        using var criada = await EnviarVendaAsync(admin, VendasUrl, comando, chave, token);
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var resumo = (await criada.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        Assert.Equal("2500", resumo.TotalCentavos);
        Assert.Equal("Pendente", resumo.SituacaoPagamento);
        var url = $"{VendasUrl}/{resumo.Id:D}";
        var detalhe = await admin.GetFromJsonAsync<JsonElement>(url);
        Assert.Equal(2, detalhe.GetProperty("itens").GetArrayLength());
        Assert.Equal(3, detalhe.GetProperty("baixas").GetArrayLength());
        var movimentos = await db.MovimentosProdutoAcabado.Where(m => m.Tipo == TipoMovimentoProdutoAcabado.SaidaManual)
            .OrderBy(m => m.ChaveIdempotencia).ToListAsync();
        Assert.Equal(3, movimentos.Count);
        var fefo = movimentos.Where(m => m.ProdutoVarianteId == variante.Id).ToArray();
        Assert.Equal(new[] { maisCedo.Id, maisTarde.Id }, fefo.Select(m => m.LoteId));
        using var replay = await EnviarVendaAsync(admin, VendasUrl, comando, chave, token);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(resumo, await replay.Content.ReadFromJsonAsync<ResumoVendaExterna>());
        using var divergente = await EnviarVendaAsync(admin, VendasUrl, comando with { Comprador = "Outro nome" }, chave, token);
        Assert.Equal(HttpStatusCode.Conflict, divergente.StatusCode);
        var tentativa = $"{VendasUrl}/tentativas/{chave:D}";
        Assert.Equal(resumo, await admin.GetFromJsonAsync<ResumoVendaExterna>(tentativa));
        using var alheia = await outro.GetAsync(tentativa);
        Assert.Equal(HttpStatusCode.NotFound, alheia.StatusCode);
        var lista = (await admin.GetFromJsonAsync<ResumoVendaExterna[]>(VendasUrl + "?canal=Feira&situacao=Registrada"))!;
        Assert.Equal(resumo with { Comprador = comando.Comprador }, Assert.Single(lista));
        var estorno = await Repositorio(db).EstornarAsync(new(fefo[0].Id, Responsavel, "Teste", Guid.NewGuid().ToString("N")));
        Assert.Equal(OperacaoProdutoAcabadoStatus.ConflitoConcorrencia, estorno.Status);
        Assert.Single(await db.Set<VendaExterna>().ToListAsync());
        Assert.Equal(8, await db.MovimentosProdutoAcabado.CountAsync());
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_RecebimentosConcorrentesEReplayOriginal()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2);
        using var factory = CriarApiPedidos(banco, relogio);
        using var admin = ClienteHttpPedidos(factory, Responsavel, XaquiamuniRoles.Administrador);
        var token = await CsrfPedidosAsync(admin);
        var dados = NovaVenda([new(produto.Id, variante.Id, 1, 1000)]) with { RecebimentoInicial = new(400, Hoje, "Pix") };
        var chaveCriar = Guid.NewGuid();
        using var criada = await EnviarVendaAsync(admin, VendasUrl, dados, chaveCriar, token);
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var parcial = (await criada.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        Assert.Equal("Parcial", parcial.SituacaoPagamento);
        Assert.Equal("600", parcial.SaldoCentavos);
        var filtradas = (await admin.GetFromJsonAsync<ResumoVendaExterna[]>(VendasUrl + "?pagamento=Parcial"))!;
        Assert.Equal(parcial.Id, Assert.Single(filtradas).Id);
        var url = $"{VendasUrl}/{parcial.Id:D}";
        using var pagaInvalida = await EnviarVendaAsync(admin, url + "/recebimentos", new ReceberVendaExternaInput(601, Hoje, "Pix"), Guid.NewGuid(), token, parcial.Versao);
        Assert.Equal(HttpStatusCode.Conflict, pagaInvalida.StatusCode);
        using var cancelamentoParcial = await EnviarVendaAsync(admin, url + "/cancelar", new { motivo = "Teste" }, Guid.NewGuid(), token, parcial.Versao);
        Assert.Equal(HttpStatusCode.Conflict, cancelamentoParcial.StatusCode);
        var chaves = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var pagamento = new ReceberVendaExternaInput(600, Hoje, "Dinheiro");
        var respostas = await Task.WhenAll(chaves.Select(c => EnviarVendaAsync(admin, url + "/recebimentos", pagamento, c, token, parcial.Versao)));
        using var aceita = Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.OK);
        using var recusada = Assert.Single(respostas, r => r.StatusCode == HttpStatusCode.Conflict);
        var paga = (await aceita.Content.ReadFromJsonAsync<ResumoVendaExterna>())!;
        Assert.Equal("Paga", paga.SituacaoPagamento);
        Assert.Equal("0", paga.SaldoCentavos);
        Assert.NotEqual(parcial.Versao, paga.Versao);
        var chaveAceita = ReferenceEquals(aceita, respostas[0]) ? chaves[0] : chaves[1];
        using var replayPagamento = await EnviarVendaAsync(admin, url + "/recebimentos", pagamento, chaveAceita, token, parcial.Versao);
        Assert.Equal(paga, await replayPagamento.Content.ReadFromJsonAsync<ResumoVendaExterna>());
        Assert.Equal(paga, await admin.GetFromJsonAsync<ResumoVendaExterna>(
            $"{VendasUrl}/tentativas/{chaveAceita:D}?operacao=receber"));
        Assert.Empty((await admin.GetFromJsonAsync<ResumoVendaExterna[]>(VendasUrl + "?pagamento=Parcial"))!);
        using var replayCriacao = await EnviarVendaAsync(admin, VendasUrl, dados, chaveCriar, token);
        Assert.Equal(parcial, await replayCriacao.Content.ReadFromJsonAsync<ResumoVendaExterna>());
        using var cancelarPaga = await EnviarVendaAsync(admin, url + "/cancelar", new { motivo = "Teste" }, Guid.NewGuid(), token, paga.Versao);
        Assert.Equal(HttpStatusCode.Conflict, cancelarPaga.StatusCode);
        var pagaNaHora = await Repositorio(db).CriarAsync(dados with { Comprador = null,
            RecebimentoInicial = new(1000, Hoje, "Pix") }, Responsavel, Guid.NewGuid(), default);
        Assert.Equal("Paga", pagaNaHora.Venda?.SituacaoPagamento);
        Assert.Equal(3, await db.Set<RecebimentoVendaExterna>().CountAsync());
        Assert.Equal(2, await db.Set<BaixaVendaExterna>().CountAsync());
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_CancelaUmaVezERecusaLoteVencido()
    {
        var relogio = new RelogioSqlControlado { Agora = Agora };
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: relogio);
        await using var db = banco.CreateVerificationContext();
        var (produto, variante, _) = await CriarProdutoCompravelAsync(db);
        await EntrarAsync(db, variante.Id, 2, Hoje);
        relogio.Agora = Agora.AddSeconds(1);
        await using var escopo = banco.Services.CreateAsyncScope();
        var repo = escopo.ServiceProvider.GetRequiredService<IGerenciarVendasExternas>();
        var comando = NovaVenda([new(produto.Id, variante.Id, 1, 1000)]);
        Assert.Equal(VendaExternaStatus.Invalida, (await repo.CriarAsync(comando with { Comprador = null }, Responsavel, Guid.NewGuid(), default)).Status);
        var venda = await repo.CriarAsync(comando, Responsavel, Guid.NewGuid(), default);
        Assert.Equal(VendaExternaStatus.Sucesso, venda.Status);
        var cancelamento = new CancelarVendaExternaInput("Registro incorreto");
        var chave = Guid.NewGuid();
        Assert.Equal(VendaExternaStatus.Sucesso, (await repo.CancelarAsync(venda.Venda!.Id, cancelamento, Responsavel, chave, default, venda.Venda.Versao)).Status);
        Assert.Equal(VendaExternaStatus.Repetida, (await repo.CancelarAsync(venda.Venda.Id, cancelamento, Responsavel, chave, default, venda.Venda.Versao)).Status);
        Assert.Equal(VendaExternaStatus.VersaoDesatualizada, (await repo.CancelarAsync(venda.Venda.Id, cancelamento, Responsavel, Guid.NewGuid(), default, venda.Venda.Versao)).Status);
        var compensado = await db.Set<BaixaVendaExterna>().SingleAsync();
        var compensacao = await db.MovimentosProdutoAcabado.SingleAsync(m => m.Id == compensado.MovimentoCancelamentoId);
        Assert.Equal(compensado.MovimentoId, compensacao.MovimentoOriginalId);
        Assert.Equal(2, await db.SaldosProdutoAcabado.SumAsync(s => s.QuantidadeVendavel));
        relogio.Agora = Agora.AddMinutes(5);
        var segunda = await repo.CriarAsync(comando, Responsavel, Guid.NewGuid(), default);
        Assert.Equal(VendaExternaStatus.Sucesso, segunda.Status);
        relogio.Agora = Agora.AddDays(1);
        Assert.Equal(VendaExternaStatus.EstoqueInelegivel, (await repo.CancelarAsync(segunda.Venda!.Id, cancelamento, Responsavel, Guid.NewGuid(), default, segunda.Venda.Versao)).Status);
        Assert.Equal(1, await db.SaldosProdutoAcabado.SumAsync(s => s.QuantidadeVendavel));
        Assert.Equal(1, await db.MovimentosProdutoAcabado.CountAsync(m => m.Tipo == TipoMovimentoProdutoAcabado.Estorno));
    }

    [SqlServerIntegrationFact]
    public async Task VendasExternas_DisputaCheckoutPelaUltimaUnidade()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(dbContextInterceptor: new RelogioSqlControlado { Agora = Agora });
        await using var seed = banco.CreateVerificationContext();
        var cliente = await CriarClienteCompraAsync(seed);
        var (produto, variante, _) = await CriarProdutoCompravelAsync(seed);
        await EntrarAsync(seed, variante.Id, 1);
        await using var vendaDb = banco.CreateVerificationContext();
        await using var compraDb = banco.CreateVerificationContext();
        var largada = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        async Task<T> Executar<T>(Func<Task<T>> func) { await largada.Task; return await func(); }
        var venda = Executar(() => Repositorio(vendaDb).CriarAsync(NovaVenda([new(produto.Id, variante.Id, 1, 1000)]),
            Responsavel, Guid.NewGuid(), default));
        var compra = Executar(() => Compra(compraDb).ExecuteAsync(new(cliente, Guid.NewGuid(), [new(produto.Id, variante.Id, 1)])));
        largada.SetResult();
        await Task.WhenAll(venda, compra);
        var vendas = await seed.Set<VendaExterna>().CountAsync();
        var reservas = await seed.ReservasProdutoAcabado.CountAsync();
        Assert.Equal(1, vendas + reservas);
        Assert.Equal(vendas == 1 ? VendaExternaStatus.Sucesso : VendaExternaStatus.Conflito, venda.Result.Status);
        Assert.Equal(reservas == 1 ? CriarPedidoCompraStatus.Sucesso : CriarPedidoCompraStatus.SaldoInsuficiente, compra.Result.Status);
        Assert.Equal(vendas, await seed.Set<BaixaVendaExterna>().CountAsync());
        Assert.Equal(reservas, await seed.SaldosProdutoAcabado.SumAsync(s => s.QuantidadeVendavel));
    }

    private static CriarVendaExternaInput NovaVenda(IReadOnlyList<ItemVendaExternaInput> itens) =>
        new("Feira", null, Hoje, "Comprador de teste", null, itens, null);

    private static async Task<HttpResponseMessage> EnviarVendaAsync(HttpClient client, string url, object corpo, Guid chave, string? csrf = null, Guid? versao = null, HttpMethod? metodo = null)
    {
        using var request = new HttpRequestMessage(metodo ?? HttpMethod.Post, url) { Content = JsonContent.Create(corpo) };
        request.Headers.Add("Idempotency-Key", chave.ToString("D"));
        if (csrf is not null) request.Headers.Add("X-XSRF-TOKEN", csrf);
        if (versao.HasValue) request.Headers.IfMatch.ParseAdd($"\"{versao.Value:D}\"");
        return await client.SendAsync(request);
    }
}
