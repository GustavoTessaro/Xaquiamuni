using Xaquiamuni.Api.Agenda;
using Xaquiamuni.Api.Autenticacao;
using Xaquiamuni.Api.Catalogo;
using Xaquiamuni.Api.Estoque;
using Xaquiamuni.Api.Dashboard;
using Xaquiamuni.Api.Financeiro;
using Xaquiamuni.Api.Middleware;
using Xaquiamuni.Api.Pedidos;
using Xaquiamuni.Api.Autorizacao;
using Xaquiamuni.Infraestrutura;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsProduction())
    ProductionConfiguration.Validate(builder.Configuration);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddDataProtection();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddProductImageCleanupWorker();
builder.Services.AddXaquiamuniAuthentication();
builder.Services.AddXaquiamuniAntiforgery();
builder.Services.AddXaquiamuniAuthorization();
builder.Services.AddResendConfirmationEmailRateLimiting();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.Use(async (context, next) =>
{
    var isAuthenticationWrite =
        HttpMethods.IsPost(context.Request.Method)
        && (string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.RegisterEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.LoginEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.ConfirmEmailEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.ResendConfirmationEmailEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.ForgotPasswordEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.ResetPasswordEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AuthEndpoints.LogoutEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AdminAuthEndpoints.LoginEndpoint,
                StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                context.Request.Path.Value,
                AdminAuthEndpoints.LogoutEndpoint,
                StringComparison.OrdinalIgnoreCase));
    var isCurrentClientRequest =
        HttpMethods.IsGet(context.Request.Method)
        && string.Equals(
            context.Request.Path.Value,
            AuthEndpoints.MeEndpoint,
            StringComparison.OrdinalIgnoreCase)
        || HttpMethods.IsGet(context.Request.Method)
            && string.Equals(
                context.Request.Path.Value,
                AdminAuthEndpoints.MeEndpoint,
                StringComparison.OrdinalIgnoreCase);

    if (isAuthenticationWrite || isCurrentClientRequest
        || context.Request.Path == AuthEndpoints.RequestPasswordChangeEndpoint
        || context.Request.Path.StartsWithSegments(PedidosClienteEndpoints.BasePath)
        || context.Request.Path.StartsWithSegments(AdminPedidosEndpoints.BasePath)
        || context.Request.Path.StartsWithSegments(PagamentoPixManualEndpoints.AdminPath))
    {
        context.Response.Headers.CacheControl = "no-store";
    }

    await next(context);
});

app.UseHttpsRedirection();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapGet("/api/cep/{cep}", async (string cep, Xaquiamuni.Aplicacao.Pedidos.IConsultaCep consulta,
    HttpContext contexto, CancellationToken ct) =>
{
    contexto.Response.Headers.CacheControl = "no-store";
    var resultado = await consulta.ConsultarAsync(cep, ct);
    if (resultado.Endereco is { Uf: not null, Cidade: not null } encontrado)
        return Results.Ok(encontrado);
    var codigo = resultado.Codigo ?? "cep_nao_encontrado";
    return Results.Json(new { codigo }, statusCode: codigo switch
    {
        "cep_invalido" => 400,
        "cep_indisponivel" => 503,
        _ => 404
    });
}).AllowAnonymous().RequireRateLimiting(Xaquiamuni.Api.Autenticacao.ResendConfirmationEmailRateLimiting.CepPolicyName);
app.MapXaquiamuniCsrfEndpoint();
app.MapXaquiamuniAuthEndpoints();
app.MapXaquiamuniAdminAuthEndpoints();
app.MapAdminCategoriaEndpoints();
app.MapAdminFornecedorEndpoints();
app.MapAdminComprasMateriasPrimasEndpoints();
app.MapAdminReceitasProducaoEndpoints();
app.MapAdminOrdensProducaoEndpoints();
app.MapAdminVendasExternasEndpoints();
app.MapAdminFinanceiroEndpoints();
app.MapAdminAgendaEndpoints();
app.MapAdminDashboardEndpoints();
app.MapAdminProdutoEndpoints();
app.MapAdminPromocaoEndpoints();
app.MapAdminPromocoesFreteEndpoints();
app.MapAdminProdutoImagemEndpoints();
app.MapAdminEstoqueInsumoEndpoints();
app.MapAdminEstoqueProdutoAcabadoEndpoints();
app.MapCatalogoPublicoEndpoints();
app.MapTemaLojaEndpoints();
app.MapConfiguracoesAtendimentoEndpoints();
app.MapPedidosClienteEndpoints();
app.MapCotacoesCorreiosEndpoints();
app.MapAdminPedidosEndpoints();
app.MapPagamentoPixManualEndpoints();
app.MapComprovantesPixEndpoints();

app.Run();

public partial class Program;
