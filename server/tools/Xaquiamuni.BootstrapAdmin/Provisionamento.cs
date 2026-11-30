using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xaquiamuni.Aplicacao.Cadastro;
using Xaquiamuni.Infraestrutura.Identidade;
using Xaquiamuni.Infraestrutura.Persistencia;

namespace Xaquiamuni.BootstrapAdmin;

internal sealed class Provisionamento(XaquiamuniDbContext db, UserManager<XaquiamuniUser> usuarios,
    RoleManager<IdentityRole<Guid>> papeis, DestinoBootstrap destino)
{
    internal static ServiceCollection Servicos(DestinoBootstrap destino)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(destino);
        services.AddDbContext<XaquiamuniDbContext>(options => options.UseSqlServer(destino.Conexao));
        services.AddXaquiamuniIdentityStores();
        services.AddScoped<Provisionamento>();
        return services;
    }

    internal static string ValidarEmail(string? entrada)
    {
        var email = entrada?.Trim();
        if (email is null || email.Length > 256 || email.Any(char.IsControl)
            || !new CadastroClienteInputValidator().ValidateEmail(email).Valido)
            throw new RecusaBootstrap("E-mail inválido.");
        return email;
    }

    internal async Task<Verificacao> VerificarAsync(CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var alvo = await ValidarDestinoAsync(ct);
            var migrations = await ValidarSchemaAsync(ct);
            var estado = await EstadoAsync(null, ct);
            var cliente = await papeis.RoleExistsAsync(XaquiamuniRoles.Cliente);
            return new(alvo, migrations, estado.Papel is not null, cliente, estado.Administradores.Length);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    internal async Task<Resultado> CriarAsync(string email, string senha, CancellationToken ct)
    {
        email = ValidarEmail(email);
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var alvo = await ValidarDestinoAsync(ct);
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var bloqueio = await db.Database.SqlQueryRaw<int>("""
                DECLARE @resultado int;
                EXEC @resultado = sys.sp_getapplock @Resource = N'Xaquiamuni.BootstrapAdmin',
                    @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000,
                    @DbPrincipal = 'public';
                SELECT @resultado AS [Value];
                """).ToListAsync(ct);
            if (bloqueio.Single() < 0)
                throw new RecusaBootstrap("Bootstrap ocupado. Repita o pré-voo.");

            await ValidarSchemaAsync(ct);
            var estado = await EstadoAsync(email, ct);
            if (estado.Administradores.Length > 1)
                return new("estado-inconsistente", null, alvo);
            if (estado.Conta is { } conta)
            {
                if (estado.Administradores.Contains(conta.Id))
                {
                    var roles = await usuarios.GetRolesAsync(conta);
                    var perfil = await db.ClientePerfis.AnyAsync(p => p.UserId == conta.Id, ct);
                    if (!perfil && roles.Count == 1 && roles[0] == XaquiamuniRoles.Administrador
                        && conta.NormalizedEmail == usuarios.NormalizeEmail(email)
                        && conta.NormalizedUserName == usuarios.NormalizeName(email)
                        && await usuarios.HasPasswordAsync(conta))
                        return new("ja-existe", conta.Id, alvo);
                    return new("estado-inconsistente", null, alvo);
                }
                return new("conta-incompativel", null, alvo);
            }
            if (estado.Administradores.Length == 1)
                return new("outro-admin", null, alvo);

            if (estado.Papel is null)
                Exigir(await papeis.CreateAsync(new IdentityRole<Guid>(XaquiamuniRoles.Administrador)),
                    "Identity recusou a criação de ADMIN.");

            var novo = new XaquiamuniUser { Email = email, UserName = email };
            Exigir(await usuarios.CreateAsync(novo, senha), "Identity recusou o e-mail ou a senha.");
            Exigir(await usuarios.AddToRoleAsync(novo, XaquiamuniRoles.Administrador), "Identity recusou a atribuição de ADMIN.");
            await tx.CommitAsync(ct);
            return new("criado", novo.Id, alvo);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private async Task<Alvo> ValidarDestinoAsync(CancellationToken ct)
    {
        var dados = await db.Database.SqlQueryRaw<Alvo>("""
            SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS Servidor,
                DB_NAME() AS Banco, CONVERT(int, SERVERPROPERTY('EngineEdition')) AS Edicao,
                ORIGINAL_LOGIN() AS Operador
            """).ToListAsync(ct);
        var alvo = dados.Single();
        destino.ValidarConectado(alvo.Servidor, alvo.Banco, alvo.Edicao);
        return alvo;
    }

    private async Task<Estado> EstadoAsync(string? email, CancellationToken ct)
    {
        var admin = XaquiamuniRoles.Administrador;
        var normalizado = papeis.NormalizeKey(admin);
        var encontrados = await db.Roles.AsNoTracking()
            .Where(role => role.Name == admin || role.NormalizedName == normalizado).Take(2).ToListAsync(ct);
        if (encontrados.Count > 1 || encontrados is [{ } divergente]
            && (divergente.Name != admin || divergente.NormalizedName != normalizado))
            throw new RecusaBootstrap("O papel ADMIN está inconsistente.");
        var papel = encontrados.SingleOrDefault();
        var administradores = papel is null ? [] : await db.UserRoles
            .Where(vinculo => vinculo.RoleId == papel.Id)
            .Select(vinculo => vinculo.UserId).Take(2).ToArrayAsync(ct);
        if (email is null)
            return new(papel, administradores, null);
        var nomeNormalizado = usuarios.NormalizeName(email);
        var emailNormalizado = usuarios.NormalizeEmail(email);
        var contas = await db.Users.AsNoTracking()
            .Where(u => u.NormalizedEmail == emailNormalizado || u.NormalizedUserName == nomeNormalizado)
            .Take(2).ToListAsync(ct);
        if (contas.Count > 1)
            throw new RecusaBootstrap("Existem contas conflitantes para o e-mail informado.");
        return new(papel, administradores, contas.SingleOrDefault());
    }

    private async Task<int> ValidarSchemaAsync(CancellationToken ct)
    {
        var aplicadas = (await db.Database.GetAppliedMigrationsAsync(ct)).ToArray();
        if (aplicadas.Length == 0 || !aplicadas.SequenceEqual(db.Database.GetMigrations(), StringComparer.Ordinal))
            throw new RecusaBootstrap("Histórico de migrations ausente, pendente ou incompatível.");

        // Projeta o schema dos stores sem carregar credenciais persistidas.
        await db.Users.FromSqlRaw("SELECT TOP (0) * FROM [dbo].[AspNetUsers]").AsNoTracking().ToListAsync(ct);
        await db.Roles.FromSqlRaw("SELECT TOP (0) * FROM [dbo].[AspNetRoles]").AsNoTracking().ToListAsync(ct);
        await db.UserRoles.FromSqlRaw("SELECT TOP (0) * FROM [dbo].[AspNetUserRoles]").AsNoTracking().ToListAsync(ct);
        await db.ClientePerfis.FromSqlRaw("SELECT TOP (0) * FROM [dbo].[ClientePerfis]").AsNoTracking().ToListAsync(ct);
        return aplicadas.Length;
    }

    private static void Exigir(IdentityResult resultado, string mensagem)
    {
        if (!resultado.Succeeded)
            throw new RecusaBootstrap(mensagem);
    }

    private sealed record Estado(IdentityRole<Guid>? Papel, Guid[] Administradores, XaquiamuniUser? Conta);
}

internal sealed record Alvo(string Servidor, string Banco, int Edicao, string? Operador);
internal sealed record Verificacao(Alvo Alvo, int Migrations, bool PapelAdmin, bool PapelCliente, int Administradores);
internal sealed record Resultado(string Estado, Guid? Usuario, Alvo Alvo);
