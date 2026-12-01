using System.Data.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Xaquiamuni.BootstrapAdmin;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.Tests.Integration;

[Trait("Category", "SqlServerIntegration")]
public sealed class BootstrapAdminSqlServerIntegrationTests
{
    internal const string Email = "bootstrap@example.test";
    internal const string Senha = "Sintetica de teste 847!";

    internal static ServiceCollection Servicos(SqlServerTestDatabase banco, IInterceptor? interceptor = null)
    {
        var id = Guid.ParseExact(banco.NomeBanco["Xaquiamuni_IntegrationTest_".Length..], "N");
        var services = Provisionamento.Servicos(DestinoBootstrap.Fixture(banco.ConexaoIsolada, id));
        if (interceptor is not null)
            services.AddDbContext<XaquiamuniDbContext>(options => options.AddInterceptors(interceptor));
        return services;
    }

    [SqlServerIntegrationFact]
    public async Task PreVooEEntradasRecusadasNaoEscrevem()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
        await using var services = Servicos(banco).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var ferramenta = scope.ServiceProvider.GetRequiredService<Provisionamento>();
        using var saida = new StringWriter();
        Assert.Equal(0, await ConsoleBootstrap.OperarAsync(ferramenta, true, saida,
            () => throw new InvalidOperationException(), _ => throw new InvalidOperationException(), default));
        Assert.Contains("\"permissoesDeEscritaVerificadas\":false", saida.ToString());
        foreach (var entradas in new[] { new[] { Email, "nao" }, new[] { Email }, new[] { "inválido" } })
        {
            var linhas = new Queue<string>(entradas);
            await Assert.ThrowsAsync<RecusaBootstrap>(() => ConsoleBootstrap.OperarAsync(ferramenta, false, saida,
                () => linhas.TryDequeue(out var linha) ? linha : null, _ => throw new InvalidOperationException(), default));
        }
        var validas = new Queue<string>([Email, banco.NomeBanco]);
        var senhas = new Queue<string>([Senha, Senha + "extra"]);
        await Assert.ThrowsAsync<RecusaBootstrap>(() => ConsoleBootstrap.OperarAsync(ferramenta, false, saida,
            validas.Dequeue, _ => senhas.Dequeue(), default));
        await Assert.ThrowsAsync<RecusaBootstrap>(() => ferramenta.CriarAsync(Email, "fraca", default));
        Assert.DoesNotContain(Senha, saida.ToString());
        await ConfirmarSemAdmin(banco);
    }

    [SqlServerIntegrationFact]
    public async Task SaidaOperacionalNaoContemEmailOuSenha()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
        await using var services = Servicos(banco).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var ferramenta = scope.ServiceProvider.GetRequiredService<Provisionamento>();
        using var saida = new StringWriter();

        var dados = new Queue<string>([Email, banco.NomeBanco, Senha, Senha + "diferente"]);
        Assert.Equal(2, await ConsoleBootstrap.ExecutarAsync(["--apply"], saida,
            (_, ct) => ConsoleBootstrap.OperarAsync(ferramenta, false, saida,
                () => dados.Dequeue(), _ => dados.Dequeue(), ct)));
        Assert.DoesNotContain(Email, saida.ToString());
        Assert.DoesNotContain(Senha, saida.ToString());

        saida.GetStringBuilder().Clear();
        dados = new Queue<string>([Email, banco.NomeBanco, Senha, Senha]);
        Assert.Equal(0, await ConsoleBootstrap.ExecutarAsync(["--apply"], saida,
            (_, ct) => ConsoleBootstrap.OperarAsync(ferramenta, false, saida,
                () => dados.Dequeue(), _ => dados.Dequeue(), ct)));
        Assert.DoesNotContain(Email, saida.ToString());
        Assert.DoesNotContain(Senha, saida.ToString());
        Assert.DoesNotContain("\"usuarioId\"", saida.ToString());
        Assert.DoesNotContain("\"principalSql\"", saida.ToString());
    }

    [SqlServerIntegrationFact]
    public async Task MigrationsPendentesESchemaAusenteBloqueiam()
    {
        await using var pendente = await SqlServerTestDatabase.CreateAsync(
            targetMigration: "20261111054514_InitialIdentitySchema");
        await using var services = Servicos(pendente).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var ferramenta = scope.ServiceProvider.GetRequiredService<Provisionamento>();
        await Assert.ThrowsAsync<RecusaBootstrap>(() => ferramenta.VerificarAsync(default));
        await using var db = pendente.CreateVerificationContext();
        await db.Database.ExecuteSqlRawAsync("DROP TABLE [dbo].[__EFMigrationsHistory]");
        await Assert.ThrowsAsync<RecusaBootstrap>(() => ferramenta.VerificarAsync(default));
        Assert.Empty(await db.Users.ToListAsync());
    }

    [SqlServerIntegrationFact]
    public async Task DuasExecucoesMesmoEmailEEmailsDiferentesCriamUmAdmin()
    {
        foreach (var emailConcorrente in new[] { Email.ToUpperInvariant(), "outro@example.test" })
        {
            await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
            await using var services = Servicos(banco).BuildServiceProvider();
            var resultados = await Task.WhenAll(Criar(services, Email), Criar(services, emailConcorrente));
            var criado = Assert.Single(resultados, r => r.Estado == "criado");
            Assert.Contains(resultados, r => r.Estado == (emailConcorrente.Contains("outro") ? "outro-admin" : "ja-existe"));
            await using var db = banco.CreateVerificationContext();
            var conta = Assert.Single(await db.Users.ToListAsync());
            Assert.Equal(criado.Usuario, conta.Id);
            Assert.False(conta.EmailConfirmed);
            var papel = Assert.Single(await db.UserRoles.ToListAsync());
            Assert.Equal(XaquiamuniRoles.Administrador, (await db.Roles.FindAsync(papel.RoleId))!.Name);
            Assert.Empty(await db.ClientePerfis.ToListAsync());
            Assert.Empty(await db.Produtos.ToListAsync());
            Assert.Empty(await db.Pedidos.ToListAsync());
            Assert.Empty(await db.ConfiguracoesPixManual.ToListAsync());
            Assert.Equal("ja-existe", (await Criar(services, conta.Email!, "senha diferente")).Estado);
            Assert.Equal(conta.PasswordHash, await db.Users.Select(u => u.PasswordHash).SingleAsync());
            Assert.Equal(conta.SecurityStamp, await db.Users.Select(u => u.SecurityStamp).SingleAsync());
        }
    }

    [SqlServerIntegrationFact]
    public async Task ClientePreexistenteNuncaEAlterado()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
        await using var services = Servicos(banco).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var manager = scope.ServiceProvider.GetRequiredService<UserManager<XaquiamuniUser>>();
        var cliente = new XaquiamuniUser { Email = Email, UserName = Email };
        Assert.True((await manager.CreateAsync(cliente, Senha)).Succeeded);
        Assert.True((await manager.AddToRoleAsync(cliente, XaquiamuniRoles.Cliente)).Succeeded);
        Assert.Equal("conta-incompativel", (await Criar(services, Email)).Estado);
        await using var db = banco.CreateVerificationContext();
        var lido = Assert.Single(await db.Users.ToListAsync());
        Assert.Equal(cliente.SecurityStamp, lido.SecurityStamp);
        Assert.Equal(cliente.PasswordHash, lido.PasswordHash);
        Assert.False(lido.EmailConfirmed);
        Assert.Single(await db.UserRoles.ToListAsync());
        Assert.False(await db.Roles.AnyAsync(r => r.Name == XaquiamuniRoles.Administrador));
    }

    [SqlServerIntegrationFact]
    public async Task RollbackAposUsuarioEAtribuicaoERecuperacaoAposCommit()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
        foreach (var ponto in new IInterceptor[] { new FalharDepoisDeSalvar(2), new FalharDepoisDeSalvar(3), new FalharNoCommit(false) })
        {
            await using var falha = Servicos(banco, ponto).BuildServiceProvider();
            await Assert.ThrowsAsync<InvalidOperationException>(() => Criar(falha, Email));
            await ConfirmarSemAdmin(banco);
        }
        await using var perda = Servicos(banco, new FalharNoCommit(true)).BuildServiceProvider();
        await Assert.ThrowsAsync<InvalidOperationException>(() => Criar(perda, Email));
        await using var normal = Servicos(banco).BuildServiceProvider();
        Assert.Equal("ja-existe", (await Criar(normal, Email)).Estado);
    }

    [SqlServerIntegrationFact]
    public async Task FalhaIntermediariaConcorrenteLiberaLockParaOutraExecucao()
    {
        await using var banco = await SqlServerTestDatabase.CreateAsync(semPix: true);
        var pausa = new PausarCriacao();
        var lockTentado = new ObservarLock();
        await using var primeiro = Servicos(banco, pausa).BuildServiceProvider();
        await using var segundo = Servicos(banco, lockTentado).BuildServiceProvider();
        var abortado = Criar(primeiro, Email);
        Task<Resultado>? concorrente = null;
        try
        {
            await pausa.CriouUsuario.Task.WaitAsync(TimeSpan.FromSeconds(10));
            concorrente = Criar(segundo, "concorrente@example.test");
            await lockTentado.Tentou.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(concorrente.IsCompleted);
        }
        finally
        {
            pausa.Liberar.TrySetResult();
            await Assert.ThrowsAsync<InvalidOperationException>(() => abortado);
            if (concorrente is not null)
                Assert.Equal("criado", (await concorrente).Estado);
        }
        await using var db = banco.CreateVerificationContext();
        Assert.Equal("concorrente@example.test", (await db.Users.SingleAsync()).Email);
    }

    private static async Task<Resultado> Criar(ServiceProvider services, string email, string senha = Senha)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<Provisionamento>().CriarAsync(email, senha, default);
    }

    private static async Task ConfirmarSemAdmin(SqlServerTestDatabase banco)
    {
        await using var db = banco.CreateVerificationContext();
        Assert.Empty(await db.Users.ToListAsync());
        Assert.Empty(await db.UserRoles.ToListAsync());
        Assert.False(await db.Roles.AnyAsync(r => r.Name == XaquiamuniRoles.Administrador));
    }

    private sealed class FalharDepoisDeSalvar(int etapa) : SaveChangesInterceptor
    {
        private int _salvamentos;
        public override ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData,
            int result, CancellationToken cancellationToken = default) =>
            ++_salvamentos == etapa ? throw new InvalidOperationException("Falha SQL sintética.") : ValueTask.FromResult(result);
    }

    private sealed class PausarCriacao : SaveChangesInterceptor
    {
        private int _salvamentos;
        public TaskCompletionSource CriouUsuario { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Liberar { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async ValueTask<int> SavedChangesAsync(SaveChangesCompletedEventData eventData, int result,
            CancellationToken cancellationToken = default)
        {
            if (++_salvamentos != 2) return result;
            CriouUsuario.SetResult();
            await Liberar.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            throw new InvalidOperationException("Falha sintética após gravação do usuário.");
        }
    }

    private sealed class ObservarLock : DbCommandInterceptor
    {
        public TaskCompletionSource Tentou { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("sp_getapplock", StringComparison.Ordinal))
                Tentou.TrySetResult();
            return ValueTask.FromResult(result);
        }
    }

    private sealed class FalharNoCommit(bool depois) : DbTransactionInterceptor
    {
        public override ValueTask<InterceptionResult> TransactionCommittingAsync(DbTransaction transaction,
            TransactionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            depois ? ValueTask.FromResult(result) : throw new InvalidOperationException("Falha antes do commit.");

        public override Task TransactionCommittedAsync(DbTransaction transaction, TransactionEndEventData eventData,
            CancellationToken cancellationToken = default) =>
            depois ? throw new InvalidOperationException("Resposta perdida.") : Task.CompletedTask;
    }
}
