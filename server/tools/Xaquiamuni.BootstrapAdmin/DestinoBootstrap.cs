using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Xaquiamuni.BootstrapAdmin;

internal sealed class DestinoBootstrap
{
    private const string SufixoAzure = ".database.windows.net";
    private readonly string _servidor;
    private readonly string _banco;
    private readonly bool _fixture;

    private DestinoBootstrap(string servidor, string banco, string conexao, bool fixture = false)
    {
        _servidor = servidor;
        _banco = banco;
        _fixture = fixture;
        Conexao = conexao;
    }

    internal string Conexao { get; }

    internal static DestinoBootstrap Configurar(string? ambiente, string? servidor, string? banco, string? conexao)
    {
        if (ambiente != "Production" || servidor is null || banco is null || conexao is null
            || !Regex.IsMatch(servidor, @"\A[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.database\.windows\.net\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)
            || !Regex.IsMatch(banco, @"\A[A-Za-z0-9][A-Za-z0-9_-]{0,127}\z")
            || Proibido(banco))
            throw new RecusaBootstrap("Configuração de Production ou destino explícito inválido.");

        var sql = new SqlConnectionStringBuilder(conexao);
        var entrada = new DbConnectionStringBuilder { ConnectionString = conexao };
        var chaves = new HashSet<string>(
            ["Server", "Database", "Authentication", "Encrypt", "TrustServerCertificate", "User ID"],
            StringComparer.OrdinalIgnoreCase);
        var gerenciada = sql.Authentication is SqlAuthenticationMethod.ActiveDirectoryManagedIdentity
            or SqlAuthenticationMethod.ActiveDirectoryMSI;
        if (!entrada.Keys.Cast<string>().All(chaves.Contains)
            || !entrada.ContainsKey("Server") || !entrada.ContainsKey("Database")
            || !(string.Equals(sql.DataSource, servidor, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sql.DataSource, $"tcp:{servidor},1433", StringComparison.OrdinalIgnoreCase))
            || sql.InitialCatalog != banco || sql.TrustServerCertificate
            || sql.Encrypt == SqlConnectionEncryptOption.Optional
            || (!gerenciada && sql.Authentication != SqlAuthenticationMethod.ActiveDirectoryInteractive)
            || (!string.IsNullOrEmpty(sql.UserID) && (!gerenciada
                || !Guid.TryParseExact(sql.UserID, "D", out var id) || id == Guid.Empty)))
            throw new RecusaBootstrap("Conexão deve usar TLS verificado e identidade Entra permitida no destino declarado.");

        sql.Pooling = false;
        sql.ConnectRetryCount = 0;
        sql.ApplicationName = "Xaquiamuni.BootstrapAdmin";
        return new(servidor, banco, sql.ConnectionString);
    }

    private static bool Proibido(string banco) =>
        new[] { "master", "model", "msdb", "tempdb", "resource", "distribution",
            "GeradorCertificadosDb", "NoteKeeper_GustavoTessaro_Dev", "XaquiamuniDev" }
            .Contains(banco, StringComparer.OrdinalIgnoreCase)
        || Regex.IsMatch(banco, @"IntegrationTest|ResendTest|Demonstracao|(?:^|[-_])(?:dev|test|testing|demo|staging|homologacao)(?:$|[-_])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    internal void ValidarConectado(string servidor, string banco, int edicao)
    {
        var esperado = _fixture ? _servidor : _servidor[..^SufixoAzure.Length];
        if (banco != _banco || (_fixture ? edicao != 4 : edicao != 5)
            || !(string.Equals(servidor, esperado, StringComparison.OrdinalIgnoreCase)
                || (!_fixture && string.Equals(servidor, _servidor, StringComparison.OrdinalIgnoreCase))))
            throw new RecusaBootstrap("O destino conectado diverge do destino autorizado.");
    }

    internal static DestinoBootstrap Fixture(string conexao, Guid id)
    {
        var sql = new SqlConnectionStringBuilder(conexao);
        if (sql.DataSource != @".\SQLEXPRESS" || !sql.IntegratedSecurity || id == Guid.Empty
            || sql.InitialCatalog != $"Xaquiamuni_IntegrationTest_{id:N}")
            throw new RecusaBootstrap("Fixture SQL inválida.");
        return new(Environment.MachineName + @"\SQLEXPRESS", sql.InitialCatalog, conexao, fixture: true);
    }
}

internal sealed class RecusaBootstrap(string mensagem) : Exception(mensagem);
