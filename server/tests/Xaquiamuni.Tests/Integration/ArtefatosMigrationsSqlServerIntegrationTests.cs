using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Xaquiamuni.Tests.Integration;

[Trait("Category", "SqlServerIntegration")]
public sealed class ArtefatosMigrationsSqlServerIntegrationTests
{
    [SqlServerIntegrationFact]
    public async Task ScriptsValidadosEmBancoVazioAnteriorEAtualizado()
    {
        await using var vazio = await SqlServerTestDatabase.CreateAsync(bancoVazio: true);
        var pasta = Environment.GetEnvironmentVariable("XAQUIAMUNI_F1416_ARTEFATOS");
        if (pasta is not null)
        {
            await Validar(vazio, pasta);
            return;
        }

        var temporario = Directory.CreateTempSubdirectory("xaquiamuni-migrations-test-");
        try
        {
            await using var db = vazio.CreateVerificationContext();
            var migrator = db.GetService<IMigrator>();
            await File.WriteAllTextAsync(Path.Combine(temporario.FullName, "schema.sql"),
                migrator.GenerateScript(options: MigrationsSqlGenerationOptions.NoTransactions));
            var idempotenteOriginal = Path.Combine(temporario.FullName, "idempotente-ef.sql");
            await File.WriteAllTextAsync(idempotenteOriginal,
                migrator.GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent
                    | MigrationsSqlGenerationOptions.NoTransactions));
            var preparador = EncontrarPreparador();
            var start = new ProcessStartInfo("powershell") { UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
            foreach (var argumento in new[] { "-NoProfile", "-File", preparador, "-Entrada", idempotenteOriginal,
                "-Saida", Path.Combine(temporario.FullName, "idempotente.sql") })
                start.ArgumentList.Add(argumento);
            await Executar(start);
            await Validar(vazio, temporario.FullName);
        }
        finally
        {
            foreach (var nome in new[] { "schema.sql", "idempotente.sql", "idempotente-ef.sql" })
                File.Delete(Path.Combine(temporario.FullName, nome));
            temporario.Delete();
        }
    }

    private static string EncontrarPreparador()
    {
        for (var pasta = new DirectoryInfo(AppContext.BaseDirectory); pasta is not null; pasta = pasta.Parent)
        {
            var candidato = Path.Combine(pasta.FullName, "scripts", "Preparar-ScriptIdempotente.ps1");
            if (File.Exists(candidato))
                return candidato;
        }
        throw new InvalidOperationException("Preparador do script idempotente ausente.");
    }

    private static async Task Validar(SqlServerTestDatabase vazio, string pasta)
    {
        await Aplicar(vazio, Path.Combine(pasta, "schema.sql"));
        await Conferir(vazio);

        await using var anterior = await SqlServerTestDatabase.CreateAsync(
            targetMigration: "20261130035423_RegistrarEventosFinanceirosVendaExterna");
        await Aplicar(anterior, Path.Combine(pasta, "idempotente.sql"));
        await Conferir(anterior);
        await Aplicar(anterior, Path.Combine(pasta, "idempotente.sql"));
        await Conferir(anterior);

        await using var vazioIdempotente = await SqlServerTestDatabase.CreateAsync(bancoVazio: true);
        await Aplicar(vazioIdempotente, Path.Combine(pasta, "idempotente.sql"));
        await Conferir(vazioIdempotente);

        var bundle = Path.Combine(pasta, "migrate-win-x64.exe");
        if (OperatingSystem.IsWindows() && File.Exists(bundle))
        {
            await using var destinoBundle = await SqlServerTestDatabase.CreateAsync(bancoVazio: true);
            await ExecutarBundle(destinoBundle, bundle);
            await Conferir(destinoBundle);
            await ExecutarBundle(destinoBundle, bundle);
            await Conferir(destinoBundle);
        }
    }

    private static async Task Aplicar(SqlServerTestDatabase banco, string script)
    {
        var start = new ProcessStartInfo("sqlcmd") { UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var argumento in new[] { "-S", @".\SQLEXPRESS", "-d", banco.NomeBanco, "-E", "-C",
            "-b", "-I", "-x", "-f", "65001" })
            start.ArgumentList.Add(argumento);
        // Preserva a fronteira de lote entre comandos DDL e usa a mesma conexão para toda a transação.
        var sql = await File.ReadAllTextAsync(script);
        start.RedirectStandardInput = true;
        start.StandardInputEncoding = new System.Text.UTF8Encoding(false);
        await Executar(start, $"SET XACT_ABORT ON;\nBEGIN TRANSACTION;\nGO\n{sql}\nCOMMIT;\nGO\n");
    }

    private static Task ExecutarBundle(SqlServerTestDatabase banco, string bundle)
    {
        var start = new ProcessStartInfo(bundle) { UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        start.Environment["ConnectionStrings__SqlServer"] = banco.ConexaoIsolada;
        return Executar(start);
    }

    private static async Task Executar(ProcessStartInfo start, string? sql = null)
    {
        using var processo = Process.Start(start) ?? throw new InvalidOperationException("sqlcmd indisponível.");
        var saida = processo.StandardOutput.ReadToEndAsync();
        var erros = processo.StandardError.ReadToEndAsync();
        if (sql is not null)
        {
            try { await processo.StandardInput.WriteAsync(sql); }
            catch (IOException) when (processo.HasExited) { }
            finally { processo.StandardInput.Close(); }
        }
        await processo.WaitForExitAsync();
        Assert.True(processo.ExitCode == 0, await erros + await saida);
    }

    private static async Task Conferir(SqlServerTestDatabase banco)
    {
        await using var db = banco.CreateVerificationContext();
        Assert.Equal(db.Database.GetMigrations(), await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }
}
