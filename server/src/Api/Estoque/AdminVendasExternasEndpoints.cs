using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Xaquiamuni.Api.Autenticacao;
using Xaquiamuni.Api.Autorizacao;
using Xaquiamuni.Aplicacao.Estoque;
using Xaquiamuni.Dominio.Estoque;

namespace Xaquiamuni.Api.Estoque;

public static class AdminVendasExternasEndpoints
{
    private const string Rota = "/api/admin/vendas-externas";

    public static void MapAdminVendasExternasEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(Rota).RequireAuthorization(AuthorizationPolicies.Administracao);
        group.AddEndpointFilter((context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return next(context);
        });
        group.MapGet("", ListarAsync);
        group.MapGet("/devolucoes-pendentes", async Task<IResult> (int? pagina, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            pagina is < 1 or > 10000 ? Invalida("Confira a página.") :
                Results.Ok(await vendas.ListarDevolucoesPendentesAsync(pagina ?? 1, ct)));
        group.MapGet("/{id:guid}", async Task<IResult> (Guid id, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            await vendas.ConsultarAsync(id, ct) is { } venda ? Results.Ok(venda) : Results.NotFound());
        group.MapGet("/{id:guid}/historico", async Task<IResult> (Guid id, int? pagina,
            IGerenciarVendasExternas vendas, CancellationToken ct) =>
        {
            if (pagina is < 1 or > 10000) return Invalida("Confira a página do histórico.");
            return await vendas.ConsultarHistoricoAsync(id, pagina ?? 1, ct) is { } historico
                ? Results.Ok(historico) : Results.NotFound();
        });
        group.MapGet("/tentativas/{chave:guid}", async Task<IResult> (Guid chave, string? operacao, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
        {
            if (!Autor(ctx, out var autor)) return Results.Forbid();
            if (operacao is not (null or "criar" or "receber" or "cancelar" or "editar" or "corrigir-rec" or "invalidar" or "devolver"))
                return Invalida("Informe uma operação válida.");
            return await vendas.ConsultarTentativaAsync(autor, chave, operacao ?? "criar", ct) is { } venda ? Results.Ok(venda) : Results.NotFound();
        });
        group.MapPost("", (CriarVendaExternaInput input, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarAsync(ctx, (autor, chave) => vendas.CriarAsync(input, autor, chave, ct), criar: true))
            .RequireXaquiamuniAntiforgery();
        group.MapPost("/{id:guid}/recebimentos", (Guid id, ReceberVendaExternaInput input, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarVersionadoAsync(ctx, (autor, chave, versao) => vendas.ReceberAsync(id, input, autor, chave, ct, versao)))
            .RequireXaquiamuniAntiforgery();
        group.MapPost("/{id:guid}/cancelar", (Guid id, CancelarVendaExternaInput input, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarVersionadoAsync(ctx, (autor, chave, versao) => vendas.CancelarAsync(id, input, autor, chave, ct, versao)))
            .RequireXaquiamuniAntiforgery();
        group.MapPost("/{id:guid}/recebimentos/{recebimento:guid}/corrigir", (Guid id, Guid recebimento,
            CorrigirRecebimentoExternoInput input, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarVersionadoAsync(ctx, (autor, chave, versao) => vendas.CorrigirRecebimentoAsync(id, recebimento, input, autor, chave, versao, ct)))
            .RequireXaquiamuniAntiforgery();
        group.MapPost("/{id:guid}/recebimentos/{recebimento:guid}/invalidar", (Guid id, Guid recebimento,
            InvalidarRecebimentoExternoInput input, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarVersionadoAsync(ctx, (autor, chave, versao) => vendas.InvalidarRecebimentoAsync(id, recebimento, input, autor, chave, versao, ct)))
            .RequireXaquiamuniAntiforgery();
        group.MapPost("/{id:guid}/devolucoes", (Guid id, DevolverVendaExternaInput input, HttpContext ctx,
            IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarVersionadoAsync(ctx, (autor, chave, versao) => vendas.DevolverAsync(id, input, autor, chave, versao, ct)))
            .RequireXaquiamuniAntiforgery();
        group.MapPatch("/{id:guid}", (Guid id, CorrigirVendaExternaInput input, HttpContext ctx, IGerenciarVendasExternas vendas, CancellationToken ct) =>
            OperarVersionadoAsync(ctx, (autor, chave, versao) => vendas.CorrigirAsync(id, input, autor, chave, versao, ct)))
            .RequireXaquiamuniAntiforgery();
    }

    private static async Task<IResult> ListarAsync(string? canal, string? situacao, string? pagamento, int? pagina,
        IGerenciarVendasExternas vendas, CancellationToken ct)
    {
        if (!Filtro(canal, out CanalVendaExterna? filtroCanal) || !Filtro(situacao, out SituacaoVendaExterna? filtroSituacao)
            || pagamento is not (null or "Pendente" or "Parcial" or "Paga" or "ADevolver") || pagina is < 1 or > 10000)
            return Invalida("Confira canal, situação e página.");
        return Results.Ok(await vendas.ListarAsync(filtroCanal, filtroSituacao, pagamento, pagina ?? 1, ct));
    }

    private static bool Filtro<T>(string? texto, out T? filtro) where T : struct, Enum
    {
        filtro = null;
        if (texto is null) return true;
        if (!Enum.TryParse<T>(texto, out var valor) || !Enum.IsDefined(valor) || valor.ToString() != texto) return false;
        filtro = valor;
        return true;
    }

    private static async Task<IResult> OperarAsync(HttpContext ctx, Func<Guid, Guid, Task<VendaExternaResultado>> executar,
        bool criar = false)
    {
        if (!Autor(ctx, out var autor)) return Results.Forbid();
        if (!Guid.TryParseExact(ctx.Request.Headers["Idempotency-Key"].ToString(), "D", out var chave) || chave == Guid.Empty)
            return Invalida("Informe Idempotency-Key em formato UUID.");
        var resposta = await executar(autor, chave);
        return resposta.Status switch
        {
            VendaExternaStatus.Sucesso when criar => Results.Created($"{Rota}/{resposta.Venda!.Id:D}", resposta.Venda),
            VendaExternaStatus.Sucesso or VendaExternaStatus.Repetida => Results.Ok(resposta.Venda),
            VendaExternaStatus.Ausente => Results.NotFound(),
            VendaExternaStatus.VersaoDesatualizada => Results.Problem(statusCode: 409,
                detail: "A venda mudou. Recarregue os dados e revise a operação.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "versao_desatualizada" }),
            VendaExternaStatus.EstoqueInelegivel => Results.Problem(statusCode: 409, detail: resposta.Erro,
                extensions: new Dictionary<string, object?> { ["codigo"] = "estoque_inelegivel" }),
            VendaExternaStatus.Conflito => Results.Problem(statusCode: 409, detail: resposta.Erro),
            _ => Invalida(resposta.Erro ?? "Confira os dados da venda."),
        };
    }

    private static Task<IResult> OperarVersionadoAsync(HttpContext ctx,
        Func<Guid, Guid, Guid, Task<VendaExternaResultado>> executar)
    {
        var tags = ctx.Request.Headers.IfMatch;
        if (tags.Count != 1 || tags[0] is not { Length: 38 } tag || tag[0] != '"' || tag[^1] != '"' ||
            !Guid.TryParseExact(tag.AsSpan(1, 36), "D", out var versao) || versao == Guid.Empty)
            return Task.FromResult(Results.Problem(statusCode: 400, detail: "Informe a versão da venda em If-Match.",
                extensions: new Dictionary<string, object?> { ["codigo"] = "versao_obrigatoria" }));
        return OperarAsync(ctx, (autor, chave) => executar(autor, chave, versao));
    }

    private static bool Autor(HttpContext ctx, out Guid autor) =>
        Guid.TryParse(ctx.User.FindFirstValue(ClaimTypes.NameIdentifier), out autor) && autor != Guid.Empty;

    private static ValidationProblem Invalida(string mensagem) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["venda"] = [mensagem] });
}
