using System.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xaquiamuni.Aplicacao.Autenticacao;
using Xaquiamuni.Aplicacao.Cadastro;
using Xaquiamuni.Dominio.Entidades;
using Xaquiamuni.Infraestrutura;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Persistencia;
using Xaquiamuni.Infraestrutura.Persistencia.Outbox;
using Xaquiamuni.Infraestrutura.Seguranca;

namespace Xaquiamuni.Tests.Integration;

internal sealed class SqlServerTestCleanupException(string banco, Exception inner)
    : InvalidOperationException($"Could not drop isolated database {banco}.", inner)
{
    internal string Banco { get; } = banco;
}

public sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private const string ExpectedInstance = "SQLEXPRESS";
    private readonly string _databaseName;
    private readonly string _connectionString;
    private readonly EmailOutboxTransactionProbe _emailOutboxTransactionProbe = new();
    private ServiceProvider? _serviceProvider;
    private AsyncServiceScope? _scope;
    private bool _databaseCreated;

    private SqlServerTestDatabase(string databaseName, string connectionString)
    {
        _databaseName = databaseName;
        _connectionString = connectionString;
    }

    internal string NomeBanco => _databaseCreated
        ? _databaseName : throw new InvalidOperationException("The isolated database is unavailable.");
    internal string ConexaoIsolada => _databaseCreated
        ? _connectionString : throw new InvalidOperationException("The isolated database is unavailable.");

    public IServiceProvider Services => _scope?.ServiceProvider
        ?? throw new InvalidOperationException("The SQL Server test database is not initialized.");
    public Guid? RegistrationTransactionIdAtBegin => _emailOutboxTransactionProbe.TransactionIdAtBegin;
    public Guid? OutboxTransactionIdAtEnqueue => _emailOutboxTransactionProbe.TransactionIdAtEnqueue;

    public static async Task<SqlServerTestDatabase> CreateAsync(
        bool failProfilePersistence = false,
        bool failOutboxEnqueue = false,
        string? targetMigration = null,
        IDataProtectionProvider? dataProtectionProvider = null,
        IInterceptor? dbContextInterceptor = null,
        bool semPix = false,
        bool bancoVazio = false)
    {
        var databaseName = $"{AlvoSqlE2E.Prefixo}{Guid.NewGuid():N}";
        var masterConnectionString = new SqlConnectionStringBuilder
        {
            DataSource = @".\SQLEXPRESS",
            InitialCatalog = "master",
            IntegratedSecurity = true,
            Encrypt = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        }.ConnectionString;

        await VerifyInstanceAndCreateDatabaseAsync(masterConnectionString, databaseName).ConfigureAwait(false);

        var databaseConnectionString = new SqlConnectionStringBuilder(masterConnectionString)
        {
            InitialCatalog = databaseName
        }.ConnectionString;
        var database = new SqlServerTestDatabase(databaseName, databaseConnectionString)
        {
            _databaseCreated = true
        };

        try
        {
            if (bancoVazio)
                return database;
            await database.InitializeAsync(
                failProfilePersistence,
                failOutboxEnqueue,
                targetMigration,
                dataProtectionProvider,
                dbContextInterceptor, semPix).ConfigureAwait(false);
            return database;
        }
        catch
        {
            await database.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    public XaquiamuniDbContext CreateVerificationContext()
    {
        var options = new DbContextOptionsBuilder<XaquiamuniDbContext>()
            .UseSqlServer(_connectionString)
            .Options;
        return new XaquiamuniDbContext(options);
    }

    public async Task EnableReadCommittedSnapshotAsync()
    {
        if (!_databaseCreated)
        {
            throw new InvalidOperationException("The isolated SQL Server test database is not available.");
        }

        var masterConnectionString = new SqlConnectionStringBuilder(_connectionString)
        {
            InitialCatalog = "master"
        }.ConnectionString;

        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"ALTER DATABASE {QuoteIdentifier(_databaseName)} SET READ_COMMITTED_SNAPSHOT ON WITH ROLLBACK IMMEDIATE;";
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_scope is not null)
            {
                await _scope.Value.DisposeAsync().ConfigureAwait(false);
                _scope = null;
            }

            if (_serviceProvider is not null)
            {
                await _serviceProvider.DisposeAsync().ConfigureAwait(false);
                _serviceProvider = null;
            }
        }
        finally
        {
            if (_databaseCreated)
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    SqlConnection.ClearPool(connection);
                }

                try
                {
                    await DropCreatedDatabaseAsync(_databaseName).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    throw new SqlServerTestCleanupException(_databaseName, exception);
                }
                _databaseCreated = false;
            }
        }
    }

    private async Task InitializeAsync(
        bool failProfilePersistence,
        bool failOutboxEnqueue,
        string? targetMigration,
        IDataProtectionProvider? dataProtectionProvider,
        IInterceptor? dbContextInterceptor, bool semPix)
    {
        var encryptionKey = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        var fingerprintKey = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:SqlServer"] = _connectionString,
                ["CpfProtection:CurrentEncryptionKeyVersion"] = "enc-integration",
                ["CpfProtection:EncryptionKeys:enc-integration"] = Convert.ToBase64String(encryptionKey),
                ["CpfProtection:CurrentFingerprintKeyVersion"] = "fp-integration",
                ["CpfProtection:FingerprintKeys:fp-integration"] = Convert.ToBase64String(fingerprintKey)
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDataProtection().UseEphemeralDataProtectionProvider();
        if (dataProtectionProvider is not null)
        {
            services.RemoveAll<IDataProtectionProvider>();
            services.AddSingleton(dataProtectionProvider);
        }

        services.AddInfrastructureServices(configuration);
        if (dbContextInterceptor is not null)
        {
            services.ConfigureDbContext<XaquiamuniDbContext>(
                (_, options) => options.AddInterceptors(dbContextInterceptor));
        }

        services.RemoveAll<IEmailConfirmationOutbox>();
        services.AddScoped<IEmailConfirmationOutbox>(serviceProvider =>
        {
            var context = serviceProvider.GetRequiredService<XaquiamuniDbContext>();
            var outbox = new EmailConfirmationOutbox(
                context,
                serviceProvider.GetRequiredService<TimeProvider>());
            return new ProbedEmailConfirmationOutbox(
                outbox,
                context,
                _emailOutboxTransactionProbe,
                failOutboxEnqueue);
        });
        services.RemoveAll<IClienteTransactionFactory>();
        services.AddScoped<IClienteTransactionFactory>(serviceProvider =>
        {
            var context = serviceProvider.GetRequiredService<XaquiamuniDbContext>();
            IClienteTransactionFactory transactionFactory = new ProbedTransactionFactory(
                new EfClienteTransactionFactory(context),
                context,
                _emailOutboxTransactionProbe);
            return failProfilePersistence
                ? new FailOnFinalSaveTransactionFactory(transactionFactory)
                : transactionFactory;
        });

        _serviceProvider = services.BuildServiceProvider(validateScopes: true);
        _scope = _serviceProvider.CreateAsyncScope();
        var dbContext = Services.GetRequiredService<XaquiamuniDbContext>();
        var alvo = new AlvoSqlE2E(NomeBanco);
        alvo.ValidarConfiguracao(dbContext.Database.GetConnectionString() ?? "");
        await dbContext.Database.OpenConnectionAsync().ConfigureAwait(false);
        try
        {
            await alvo.ValidarConexaoAbertaAsync(dbContext.Database.GetDbConnection()).ConfigureAwait(false);
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync().ConfigureAwait(false);
        }

        if (targetMigration is null)
        {
            await dbContext.Database.MigrateAsync().ConfigureAwait(false);
            if (!semPix)
            {
                dbContext.ConfiguracoesPixManual.Add(ConfiguracaoPixManual.Criar(
                    TipoChavePixManual.Email, "pix@example.test", "Loja de teste", null));
                await dbContext.SaveChangesAsync().ConfigureAwait(false);
            }
        }
        else
        {
            await dbContext.GetService<IMigrator>()
                .MigrateAsync(targetMigration)
                .ConfigureAwait(false);
        }

        var roleManager = Services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var roleResult = await roleManager.CreateAsync(new IdentityRole<Guid>(XaquiamuniRoles.Cliente))
            .ConfigureAwait(false);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException("Could not prepare the CLIENTE role in the isolated test database.");
        }
    }

    private static async Task VerifyInstanceAndCreateDatabaseAsync(
        string masterConnectionString,
        string databaseName)
    {
        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);

        await ValidarInstanciaMasterAsync(connection).ConfigureAwait(false);

        await using (var existenceCommand = connection.CreateCommand())
        {
            existenceCommand.CommandText = "SELECT COUNT(*) FROM sys.databases WHERE name = @databaseName;";
            existenceCommand.Parameters.Add(new SqlParameter("@databaseName", SqlDbType.NVarChar, 128)
            {
                Value = databaseName
            });
            var exists = Convert.ToInt32(await existenceCommand.ExecuteScalarAsync().ConfigureAwait(false));
            if (exists != 0)
            {
                throw new InvalidOperationException("The generated SQL Server test database name already exists.");
            }
        }

        var quotedName = QuoteIdentifier(databaseName);
        await using var createCommand = connection.CreateCommand();
        createCommand.CommandText = $"CREATE DATABASE {quotedName};";
        await createCommand.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    internal static async Task ValidarInstanciaMasterAsync(SqlConnection connection)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT CONVERT(nvarchar(128), SERVERPROPERTY('InstanceName')),
                   CONVERT(nvarchar(128), SERVERPROPERTY('MachineName')), DB_NAME();
            """;
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        if (!await reader.ReadAsync().ConfigureAwait(false) || reader.IsDBNull(0) || reader.IsDBNull(1)
            || !string.Equals(reader.GetString(0), ExpectedInstance, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(reader.GetString(1), Environment.MachineName, StringComparison.OrdinalIgnoreCase)
            || reader.GetString(2) != "master")
        {
            throw new InvalidOperationException("The SQL Server connection is not master on the local SQLEXPRESS instance.");
        }
    }

    private static async Task DropCreatedDatabaseAsync(string databaseName)
    {
        var masterConnectionString = new SqlConnectionStringBuilder
        {
            DataSource = @".\SQLEXPRESS",
            InitialCatalog = "master",
            IntegratedSecurity = true,
            Encrypt = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        }.ConnectionString;

        await using var connection = new SqlConnection(masterConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);
        await ValidarInstanciaMasterAsync(connection).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        var quotedName = QuoteIdentifier(databaseName);
        command.CommandText = $"""
            IF DB_ID(N'{databaseName}') IS NOT NULL
            BEGIN
                ALTER DATABASE {quotedName} SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE {quotedName};
            END;
            """;
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    private static string QuoteIdentifier(string value) =>
        $"[{value.Replace("]", "]]", StringComparison.Ordinal)}]";

    private sealed class FailOnFinalSaveTransactionFactory(
        IClienteTransactionFactory inner) : IClienteTransactionFactory
    {
        public async Task<IClienteTransaction> BeginTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            var transaction = await inner.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            return new FailOnFinalSaveTransaction(transaction);
        }
    }

    private sealed class FailOnFinalSaveTransaction(IClienteTransaction inner) : IClienteTransaction
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new ClientePersistenceException();

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            inner.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken = default) =>
            inner.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }

    private sealed class EmailOutboxTransactionProbe
    {
        public Guid? TransactionIdAtBegin { get; private set; }
        public Guid? TransactionIdAtEnqueue { get; private set; }

        public void RecordBegin(Guid? transactionId) => TransactionIdAtBegin = transactionId;
        public void RecordEnqueue(Guid? transactionId) => TransactionIdAtEnqueue = transactionId;
    }

    private sealed class ProbedTransactionFactory(
        IClienteTransactionFactory inner,
        XaquiamuniDbContext dbContext,
        EmailOutboxTransactionProbe transactionProbe) : IClienteTransactionFactory
    {
        public async Task<IClienteTransaction> BeginTransactionAsync(
            CancellationToken cancellationToken = default)
        {
            var transaction = await inner.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            transactionProbe.RecordBegin(dbContext.Database.CurrentTransaction?.TransactionId);
            return transaction;
        }
    }

    private sealed class ProbedEmailConfirmationOutbox(
        IEmailConfirmationOutbox inner,
        XaquiamuniDbContext dbContext,
        EmailOutboxTransactionProbe transactionProbe,
        bool failAfterEnqueue) : IEmailConfirmationOutbox
    {
        public void EnqueueEmailConfirmation(Guid userId)
        {
            inner.EnqueueEmailConfirmation(userId);
            transactionProbe.RecordEnqueue(dbContext.Database.CurrentTransaction?.TransactionId);
            if (failAfterEnqueue)
            {
                throw new InvalidOperationException("Injected Outbox enqueue failure.");
            }
        }
    }
}
