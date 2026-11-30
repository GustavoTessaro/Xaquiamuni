using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Xaquiamuni.Aplicacao.Agenda;
using Xaquiamuni.Aplicacao.Autenticacao;
using Xaquiamuni.Aplicacao.Cadastro;
using Xaquiamuni.Aplicacao.Catalogo;
using Xaquiamuni.Aplicacao.Catalogo.Imagens;
using Xaquiamuni.Aplicacao.Catalogo.Publico;
using Xaquiamuni.Aplicacao.Estoque;
using Xaquiamuni.Aplicacao.Dashboard;
using Xaquiamuni.Aplicacao.Financeiro;
using Xaquiamuni.Aplicacao.Imagens;
using Xaquiamuni.Aplicacao.Outbox;
using Xaquiamuni.Aplicacao.Pedidos;
using Xaquiamuni.Aplicacao.Seguranca;
using Xaquiamuni.Infraestrutura.Autenticacao;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Imagens;
using Xaquiamuni.Infraestrutura.Outbox;
using Xaquiamuni.Infraestrutura.Pedidos;
using Xaquiamuni.Infraestrutura.Persistencia;
using Xaquiamuni.Infraestrutura.Persistencia.Outbox;
using Xaquiamuni.Infraestrutura.Seguranca;

namespace Xaquiamuni.Infraestrutura;

public static class DependencyInjection
{
    public static IServiceCollection AddProductImageCleanupWorker(this IServiceCollection services) =>
        services.AddHostedService<LimpezaImagensProdutoBackgroundService>();

    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration,
        bool production = false)
    {
        var connectionString = configuration.GetConnectionString("SqlServer");

        services.AddDbContext<XaquiamuniDbContext>(options =>
        {
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                options.UseSqlServer(connectionString);
            }
        });
        services.AddSingleton<TimeProvider>(TimeProvider.System);
        services.AddScoped<EfPromocoes>();
        services.AddScoped<EfPromocoesFrete>();
        services.Configure<PromocoesComerciaisOptions>(configuration.GetSection("PromocoesComerciais"));
        services.Configure<EntregaCheckoutOptions>(configuration.GetSection("EntregaCheckout"));
        services.Configure<CorreiosManualOptions>(configuration.GetSection("CorreiosManual"));
        services.AddHttpClient(ConsultaViaCep.Cliente, cliente =>
        {
            cliente.BaseAddress = new Uri("https://viacep.com.br/");
            cliente.MaxResponseContentBufferSize = 16384;
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        services.AddSingleton<ConsultaViaCep>();
        services.AddScoped<IConsultaCep>(sp =>
        {
            var ambiente = sp.GetService<IHostEnvironment>();
            var config = sp.GetService<IConfiguration>() ?? configuration;
            return ambiente is null || ambiente.IsEnvironment("Testing") || config["ConsultaCep:Provedor"] == "Mapas"
                ? new ConsultaCepMapas(sp.GetRequiredService<IOptions<EntregaCheckoutOptions>>().Value.MunicipiosPorCep,
                    sp.GetRequiredService<IOptions<CorreiosManualOptions>>().Value.MunicipiosPorCep,
                    config.GetSection("ConsultaCep:Indisponiveis").Get<string[]>())
                : sp.GetRequiredService<ConsultaViaCep>();
        });
        services.AddOptions<CalendarioOperacionalEstoqueOptions>()
            .Bind(configuration.GetSection(CalendarioOperacionalEstoque.SectionName))
            .Validate(
                options => CalendarioOperacionalEstoque.ZonaValida(options.TimeZoneId),
                "Estoque:Calendario:TimeZoneId must be a valid time zone identifier.")
            .ValidateOnStart();
        services.AddSingleton<ICalendarioOperacionalEstoque, CalendarioOperacionalEstoque>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<IConsultarEnderecoPadrao, ClienteRepository>();
        services.AddScoped<IContaCliente, ClienteRepository>();
        services.AddScoped<IGerenciarComprasMateriaPrima, EfCompraMateriaPrimaRepository>();
        services.AddScoped<IConcluirOrdemProducao, EfEstoqueInsumoRepository>();
        services.AddScoped<IGerenciarOrdensProducao, EfEstoqueInsumoRepository>();
        services.AddScoped<IGerenciarReceitasProducao, EfReceitaProducaoRepository>();
        services.AddScoped<IGerenciarFornecedores, EfFornecedorRepository>();
        services.AddScoped<ICategoriaRepository, EfCategoriaRepository>();
        services.AddScoped<IExcluirCategoria, EfCategoriaRepository>();
        services.AddScoped<IGerenciarCategorias, GerenciarCategorias>();
        services.AddScoped<IProdutoRepository, EfProdutoRepository>();
        services.AddScoped<IExcluirVariante, EfExcluirVariante>();
        services.AddScoped<IExcluirProduto, EfExcluirProduto>();
        services.AddScoped<IGerenciarProdutos, GerenciarProdutos>();
        services.AddScoped<ICatalogoPublicoRepository, EfCatalogoPublicoRepository>();
        services.AddScoped<IConsultarCatalogoPublico, ConsultarCatalogoPublico>();
        services.AddScoped<IGerenciarImagensProduto, GerenciarImagensProduto>();
        services.AddScoped<IEstoqueInsumoRepository, EfEstoqueInsumoRepository>();
        services.AddScoped<IReceberCompraMateriaPrima, EfEstoqueInsumoRepository>();
        services.AddScoped<IAdministrarInsumoEstoque, AdministrarInsumoEstoque>();
        services.AddScoped<IExcluirInsumo, EfExcluirInsumo>();
        services.AddScoped<IExcluirReceita, EfExcluirReceita>();
        services.AddScoped<IConsultarDashboardAdmin, EfConsultarDashboardAdmin>();
        services.AddScoped<IEstoqueInsumoConsultaRepository, EfEstoqueInsumoConsultaRepository>();
        services.AddScoped<IConsultarEstoqueInsumo, ConsultarEstoqueInsumo>();
        services.AddScoped<IRegistrarEntradaInsumo, RegistrarEntradaInsumo>();
        services.AddScoped<ICriarPedidoCompraRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<ICotarEntrega, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<CriarPedidoCompra>();
        services.AddScoped<IConfirmarPagamentoPedidoRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<ConfirmarPagamentoPedido>();
        services.AddScoped<IPrepararPedidoCompraRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<PrepararPedidoCompra>();
        services.AddScoped<IConfirmarEntregaPedidoRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IEntregaPropriaPedido, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IEntregaPostal, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<ConfirmarEntregaPedido>();
        services.AddScoped<IEncerrarPedidoCompraRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<EncerrarPedidoCompra>();
        services.AddScoped<IConsultarPedidosCliente, EfConsultaPedidosCliente>();
        services.AddScoped<IPublicacaoTemaLoja, EfPublicacaoTemaLoja>();
        services.AddScoped<IConfiguracoesAtendimento, EfConfiguracoesAtendimento>();
        services.AddScoped<ICotacoesCorreios, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IRevisarConversaoCorreios, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IPagamentoPixManual, EfPagamentoPixManual>();
        services.AddScoped<IComprovantesPix, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IConsultarPedidosAdmin, EfConsultaPedidosAdmin>();
        services.AddScoped<IEstoqueProdutoAcabadoRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IReservaProdutoAcabadoRepository, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IReservarProdutoAcabado, ReservarProdutoAcabado>();
        services.AddScoped<ICicloReservasProdutoAcabado, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IConsumirReservasProdutoAcabado, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IRegistrarEntradaProdutoAcabado, RegistrarEntradaProdutoAcabado>();
        services.AddScoped<IRegistrarOperacaoProdutoAcabado, RegistrarOperacaoProdutoAcabado>();
        services.AddScoped<IRegistrarSaidaAutomaticaProdutoAcabado, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IGerenciarVendasExternas, EfEstoqueProdutoAcabadoRepository>();
        services.AddScoped<IGerenciarFinanceiro, EfFinanceiroRepository>();
        services.AddScoped<IGerenciarAgenda, EfAgendaRepository>();
        services.AddScoped<IContarProdutoAcabado, ContarProdutoAcabado>();
        services.AddScoped<IEstornarMovimentoProdutoAcabado, EstornarMovimentoProdutoAcabado>();
        services.AddScoped<IConfigurarPoliticaEstoqueProdutoAcabado, ConfigurarPoliticaEstoqueProdutoAcabado>();
        services.AddScoped<IEstoqueProdutoAcabadoConsultaRepository, EfEstoqueProdutoAcabadoConsultaRepository>();
        services.AddScoped<IConsultarEstoqueProdutoAcabado, ConsultarEstoqueProdutoAcabado>();
        services.AddScoped<IRegistrarSaidaInsumo, RegistrarSaidaInsumo>();
        services.AddScoped<IAjustarContagemInsumo, AjustarContagemInsumo>();
        services.AddScoped<IEstornarMovimentoInsumo, EstornarMovimentoInsumo>();
        services.AddScoped<IAtualizarPoliticaLoteInsumo, AtualizarPoliticaLoteInsumo>();
        var imagensAzure = ConfiguracaoArmazenamentoImagem.Ler(configuration, production);
        if (imagensAzure is null)
        {
            services.AddOptions<ArmazenamentoLocalImagemProdutoOptions>()
                .Bind(configuration.GetSection(ArmazenamentoLocalImagemProdutoOptions.SectionName))
                .Validate(
                    options => !string.IsNullOrWhiteSpace(options.RootPath)
                        && Path.IsPathFullyQualified(options.RootPath),
                    "ProductImages:Storage:RootPath must be an absolute path.")
                .ValidateOnStart();
            services.AddSingleton<IArmazenamentoImagemProduto, ArmazenamentoLocalImagemProduto>();
        }
        else
        {
            services.AddSingleton(_ => new ArmazenamentoAzureBlobImagemProduto(imagensAzure.CriarCliente()));
            services.AddSingleton<IArmazenamentoImagemProduto>(sp => sp.GetRequiredService<ArmazenamentoAzureBlobImagemProduto>());
            services.AddScoped<IPrepararUploadImagemProduto, PrepararUploadAzureImagemProduto>();
        }
        services.AddScoped<LimpezaImagensProduto>();
        services.AddSingleton<IProcessadorImagemProduto, ProcessadorImagemProduto>();
        services.AddSingleton<IProdutoImagemOperacaoLogger, ProdutoImagemOperacaoLogger>();
        services.AddScoped<IClienteTransactionFactory, EfClienteTransactionFactory>();
        services.AddScoped<IEmailConfirmationOutbox, EmailConfirmationOutbox>();
        services.AddScoped<IEmailConfirmationResendOutbox, SqlServerEmailConfirmationResendOutbox>();
        services.AddScoped<IEmailOutboxStore, SqlServerEmailOutboxStore>();
        services.AddScoped<IClienteIdentityService, IdentityClienteIdentityService>();
        services.AddScoped<IRoleManagerOperations, IdentityRoleManagerOperations>();
        services.AddScoped<IdentityRoleInitializer>();
        services.AddScoped<IAdministradorLoginIdentityService, IdentityAdministradorLoginService>();
        services.AddScoped<IClienteLoginIdentityService, IdentityClienteLoginService>();
        services.AddScoped<IEmailConfirmationService, IdentityEmailConfirmationService>();
        services.AddScoped<IPasswordResetTransactionCoordinator, SqlServerPasswordResetTransactionCoordinator>();
        services.AddScoped<
            IPasswordResetOutboxGenerationCancellation,
            SqlServerPasswordResetOutboxGenerationCancellation>();
        services.AddScoped<IPasswordResetService>(serviceProvider =>
            new IdentityPasswordResetService(
                serviceProvider.GetRequiredService<UserManager<XaquiamuniUser>>(),
                serviceProvider.GetRequiredService<ICredentialGenerationFingerprint>(),
                serviceProvider.GetRequiredService<IPasswordResetTransactionCoordinator>(),
                serviceProvider.GetRequiredService<IPasswordResetOutboxGenerationCancellation>()));
        services.AddScoped<IPasswordResetOutbox, SqlServerPasswordResetOutbox>();
        services.AddScoped<ISolicitarRecuperacaoSenha, SolicitarRecuperacaoSenha>();
        services.AddScoped<ISolicitarReenvioConfirmacaoEmail, SolicitarReenvioConfirmacaoEmail>();
        services.AddSingleton<IEmailConfirmationMessageComposer, EmailConfirmationMessageComposer>();
        services.AddSingleton<IPasswordResetMessageComposer, PasswordResetMessageComposer>();
        services.AddScoped<ILoginCliente, LoginCliente>();
        services.AddScoped<ILoginAdministrador, LoginAdministrador>();
        services.AddScoped<CadastroClienteInputValidator>();
        services.AddScoped<ICadastrarCliente, CadastrarCliente>();

        var identityBuilder = services
            .AddIdentityCore<XaquiamuniUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 12;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<XaquiamuniDbContext>()
            .AddSignInManager();

        identityBuilder
            .AddDefaultTokenProviders()
            .AddTokenProvider<XaquiamuniEmailConfirmationTokenProvider>(
                XaquiamuniEmailConfirmationTokenProvider.ProviderName)
            .AddTokenProvider<XaquiamuniPasswordResetTokenProvider>(
                XaquiamuniPasswordResetTokenProvider.ProviderName);
        services.Configure<IdentityOptions>(options =>
        {
            options.Tokens.EmailConfirmationTokenProvider =
                XaquiamuniEmailConfirmationTokenProvider.ProviderName;
            options.Tokens.PasswordResetTokenProvider =
                XaquiamuniPasswordResetTokenProvider.ProviderName;
        });
        services.Configure<XaquiamuniEmailConfirmationTokenProviderOptions>(options =>
        {
            options.TokenLifespan = TimeSpan.FromHours(24);
        });
        services.Configure<XaquiamuniPasswordResetTokenProviderOptions>(options =>
        {
            options.Name = XaquiamuniPasswordResetTokenProvider.ProtectionPurpose;
            options.TokenLifespan = TimeSpan.FromHours(1);
        });

        services.AddScoped<XaquiamuniSignInManager>(serviceProvider =>
        {
            var signInManager = ActivatorUtilities.CreateInstance<XaquiamuniSignInManager>(serviceProvider);
            signInManager.AuthenticationScheme = XaquiamuniIdentityDefaults.AuthenticationScheme;
            return signInManager;
        });
        services.Replace(ServiceDescriptor.Scoped<SignInManager<XaquiamuniUser>>(
            serviceProvider => serviceProvider.GetRequiredService<XaquiamuniSignInManager>()));

        services.Configure<CpfProtectionOptions>(configuration.GetSection("CpfProtection"));
        services.AddSingleton<ICpfProtectionService, AesGcmCpfProtectionService>();
        services.AddSingleton<ICredentialGenerationFingerprint, Sha256CredentialGenerationFingerprint>();
        services.Configure<EmailConfirmationEmailOptions>(
            configuration.GetSection(EmailConfirmationEmailOptions.SectionName));

        var resendEmailOptions = configuration
            .GetSection(ResendEmailOptions.SectionName)
            .Get<ResendEmailOptions>() ?? new ResendEmailOptions();
        if (resendEmailOptions.Enabled)
        {
            services.AddResendEmailSender(configuration);
        }

        var expiracaoWorkerSection = configuration.GetSection(ExpiracaoPedidosWorkerOptions.SectionName);
        services.AddOptions<ExpiracaoPedidosWorkerOptions>()
            .Bind(expiracaoWorkerSection)
            .Validate(options => options.CycleInterval >= TimeSpan.FromSeconds(5)
                && options.CycleInterval <= TimeSpan.FromHours(1), "ExpiracaoPedidosWorker:CycleInterval must be between 5 seconds and 1 hour.")
            .Validate(options => options.BatchSize is >= 1 and <= 100, "ExpiracaoPedidosWorker:BatchSize must be between 1 and 100.")
            .Validate(options => options.MaxPagesPerCycle is >= 1 and <= 20, "ExpiracaoPedidosWorker:MaxPagesPerCycle must be between 1 and 20.")
            .ValidateOnStart();
        if (expiracaoWorkerSection.GetValue<bool>(nameof(ExpiracaoPedidosWorkerOptions.Enabled)))
        {
            services.AddHostedService<ExpiracaoPedidosBackgroundService>();
        }

        var outboxWorkerSection = configuration.GetSection(EmailOutboxBackgroundServiceOptions.SectionName);
        services.AddOptions<EmailOutboxBackgroundServiceOptions>()
            .Bind(outboxWorkerSection)
            .Validate(
                options => options.CycleInterval >= EmailOutboxBackgroundServiceOptions.MinimumCycleInterval
                    && options.CycleInterval <= EmailOutboxBackgroundServiceOptions.MaximumCycleInterval,
                "EmailOutboxWorker:CycleInterval must be between 1 second and 5 minutes.")
            .Validate(
                options => options.BatchSize is >= EmailOutboxBackgroundServiceOptions.MinimumBatchSize
                    and <= EmailOutboxBackgroundServiceOptions.MaximumBatchSize,
                "EmailOutboxWorker:BatchSize must be between 1 and 100.")
            .ValidateOnStart();

        var outboxWorkerOptions = outboxWorkerSection.Get<EmailOutboxBackgroundServiceOptions>()
            ?? new EmailOutboxBackgroundServiceOptions();
        if (outboxWorkerOptions.Enabled)
        {
            if (!services.Any(descriptor => descriptor.ServiceType == typeof(IEmailSender)))
            {
                throw new InvalidOperationException(
                    "The email outbox worker requires a configured email sender.");
            }

            services.AddScoped<EmailConfirmationOutboxProcessor>();
            services.AddScoped<IEmailOutboxProcessor>(serviceProvider =>
                serviceProvider.GetRequiredService<EmailConfirmationOutboxProcessor>());
            services.AddScoped<PasswordResetOutboxProcessor>();
            services.AddScoped<IEmailOutboxProcessor>(serviceProvider =>
                serviceProvider.GetRequiredService<PasswordResetOutboxProcessor>());
            services.AddScoped<EmailOutboxDispatcher>();
            services.AddHostedService<EmailOutboxBackgroundService>();
        }

        return services;
    }
}
