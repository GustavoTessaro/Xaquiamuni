using Xaquiamuni.BootstrapAdmin;

namespace Xaquiamuni.Tests;

public sealed class BootstrapAdminTests
{
    private const string Servidor = "amostra-prod.database.windows.net";
    private const string Banco = "catalogo-prod";
    private const string Conexao = "Server=" + Servidor + ";Database=" + Banco
        + ";Authentication=Active Directory Interactive;Encrypt=Strict";

    [Theory]
    [InlineData(null)]
    [InlineData("Testing")]
    [InlineData("Staging")]
    public void RecusaAmbiente(string? ambiente) =>
        Assert.Throws<RecusaBootstrap>(() => DestinoBootstrap.Configurar(ambiente, Servidor, Banco, Conexao));

    [Theory]
    [InlineData(null)]
    [InlineData("master")]
    [InlineData("XaquiamuniDev")]
    [InlineData("Xaquiamuni_IntegrationTest_134610145e6f4eea9e111c707e6247be")]
    [InlineData("GeradorCertificadosDb")]
    [InlineData("catalogo-demo")]
    public void RecusaBanco(string? banco) =>
        Assert.Throws<RecusaBootstrap>(() => DestinoBootstrap.Configurar("Production", Servidor, banco, Conexao));

    [Theory]
    [InlineData(";TrustServerCertificate=True")]
    [InlineData(";Failover Partner=outro")]
    [InlineData(";Password=segredo-sintetico")]
    [InlineData(";Data Source=outro.database.windows.net")]
    public void RecusaConexaoInsegura(string extra) =>
        Assert.Throws<RecusaBootstrap>(() => DestinoBootstrap.Configurar("Production", Servidor, Banco, Conexao + extra));

    [Fact]
    public void ConfereBancoServidorEEdicaoConsultados()
    {
        var alvo = DestinoBootstrap.Configurar("Production", Servidor, Banco, Conexao);
        alvo.ValidarConectado("amostra-prod", Banco, 5);
        alvo.ValidarConectado(Servidor, Banco, 5);
        Assert.Throws<RecusaBootstrap>(() => alvo.ValidarConectado(Servidor, "outro", 5));
        Assert.Throws<RecusaBootstrap>(() => alvo.ValidarConectado("outro", Banco, 5));
        Assert.Throws<RecusaBootstrap>(() => alvo.ValidarConectado(Servidor, Banco, 4));
        Assert.Throws<RecusaBootstrap>(() => DestinoBootstrap.Configurar("Production", null, Banco, Conexao));
        Assert.Throws<RecusaBootstrap>(() => DestinoBootstrap.Configurar("Production", Servidor, Banco, null));
        Assert.Throws<RecusaBootstrap>(() => DestinoBootstrap.Configurar("Production", Servidor, Banco,
            Conexao.Replace("catalogo-prod", "outro", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task ArgumentosEExcecoesNaoExibemSegredos()
    {
        using var saida = new StringWriter();
        var status = await ConsoleBootstrap.ExecutarAsync(["--apply", "segredo-sintetico"], saida,
            (_, _) => throw new InvalidOperationException("Operação indevida."));
        Assert.Equal(2, status);
        status = await ConsoleBootstrap.ExecutarAsync(["--dry-run"], saida,
            (_, _) => throw new InvalidOperationException("segredo-sintetico"));
        Assert.Equal(1, status);
        Assert.DoesNotContain("segredo-sintetico", saida.ToString());
    }
}
