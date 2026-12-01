using Xaquiamuni.Api.Agenda;
using Xaquiamuni.Api.Autenticacao;
using Xaquiamuni.Api.Catalogo;
using Xaquiamuni.Api.Estoque;
using Xaquiamuni.Api.Dashboard;
using Xaquiamuni.Api.Financeiro;
using Xaquiamuni.Api.Middleware;
using Xaquiamuni.Api.Operacao;
using Xaquiamuni.Api.Pedidos;
using Xaquiamuni.Api.Autorizacao;
using Xaquiamuni.Infraestrutura;

var builder = WebApplication.CreateBuilder(args);

ProductionWebSecurity? webSecurity = null;
if (builder.Environment.IsProduction())
{
    ProductionConfiguration.Validate(builder.Configuration);
    webSecurity = ProductionWebSecurity.Read(builder.Configuration);
}

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<Prontidao>();
builder.Services.AddScoped<ISondagemSql, SondagemSql>();
var dataProtection = builder.Services.AddDataProtection();
if (webSecurity is not null)
{
    webSecurity.ConfigureKeyRing(dataProtection);
    builder.Services.Configure<ForwardedHeadersOptions>(webSecurity.ConfigureForwarding);
}
builder.Services.AddInfrastructureServices(builder.Configuration, builder.Environment.IsProduction());
builder.Services.AddProductImageCleanupWorker();
builder.Services.AddXaquiamuniAuthentication();
var googleAuthentication = GoogleAuthentication.Read(builder.Configuration);
googleAuthentication.Configure(builder);
builder.Services.AddXaquiamuniAntiforgery();
builder.Services.AddXaquiamuniAuthorization();
builder.Services.AddResendConfirmationEmailRateLimiting();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (webSecurity is not null)
    app.UseForwardedHeaders();

app.UseExceptionHandler();
googleAuthentication.ProtectCallback(app);
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    var privateApi = path.StartsWithSegments("/api")
        && !path.StartsWithSegments("/api/catalogo")
        && !path.StartsWithSegments("/api/loja")
        && !path.StartsWithSegments("/api/cep");

    context.Response.OnStarting(() =>
    {
        if (privateApi || context.Response.Headers.ContainsKey("Set-Cookie"))
            context.Response.Headers.CacheControl = "private, no-store";
        return Task.CompletedTask;
    });
    await next(context);
});

app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context =>
    {
        if (string.Equals(context.File.Name, "index.html", StringComparison.OrdinalIgnoreCase))
            context.Context.Response.Headers.CacheControl = "no-cache";
    }
});
Prontidao.Mapear(app);
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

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
googleAuthentication.MapEndpoints(app);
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

app.MapFallback(async context =>
{
    if (context.Request.Path.StartsWithSegments("/api")
        || context.Request.Path.StartsWithSegments("/health"))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var webRoot = app.Environment.WebRootPath
        ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
    var indexFile = Path.Combine(webRoot, "index.html");
    if (!File.Exists(indexFile))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.Headers.CacheControl = "no-cache";
    await context.Response.SendFileAsync(indexFile);
});

app.Run();

public partial class Program;
