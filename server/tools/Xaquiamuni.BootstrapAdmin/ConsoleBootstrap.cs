using System.Text.Json;

namespace Xaquiamuni.BootstrapAdmin;

internal static class ConsoleBootstrap
{
    internal static async Task<int> ExecutarAsync(string[] args, TextWriter saida,
        Func<bool, CancellationToken, Task<int>> executar)
    {
        if (args.Length != 1 || args[0] is not ("--dry-run" or "--apply"))
        {
            saida.WriteLine("Uso: Xaquiamuni.BootstrapAdmin --dry-run | --apply");
            return 2;
        }

        using var cancelamento = new CancellationTokenSource();
        ConsoleCancelEventHandler handler = (_, evento) =>
        {
            evento.Cancel = true;
            cancelamento.Cancel();
        };
        Console.CancelKeyPress += handler;
        try
        {
            return await executar(args[0] == "--dry-run", cancelamento.Token);
        }
        catch (RecusaBootstrap recusa)
        {
            saida.WriteLine(recusa.Message);
            return 2;
        }
        catch (OperationCanceledException)
        {
            saida.WriteLine("Operação interrompida. Execute o pré-voo para verificar o estado.");
            return 2;
        }
        catch (Exception)
        {
            saida.WriteLine("Operação sem resultado confirmado. Confira a configuração e execute o pré-voo antes de repetir.");
            return 1;
        }
        finally
        {
            Console.CancelKeyPress -= handler;
        }
    }

    internal static async Task<int> OperarAsync(Provisionamento provisionamento, bool dryRun,
        TextWriter saida, Func<string?> lerLinha, Func<CancellationToken, string> lerSenha, CancellationToken ct)
    {
        var verificacao = await provisionamento.VerificarAsync(ct);
        var alvo = verificacao.Alvo;
        saida.WriteLine(JsonSerializer.Serialize(new
        {
            ambiente = "Production",
            servidor = alvo.Servidor,
            banco = alvo.Banco,
            operacao = "primeiro-admin",
            migrations = verificacao.Migrations,
            papelAdmin = verificacao.PapelAdmin,
            papelCliente = verificacao.PapelCliente,
            administradores = verificacao.Administradores,
            candidatoAoBootstrap = verificacao.Administradores == 0,
            permissoesDeEscritaVerificadas = false
        }));
        if (dryRun) return verificacao.Administradores > 1 ? 2 : 0;

        ct.ThrowIfCancellationRequested();
        saida.Write("E-mail do administrador: ");
        var email = Provisionamento.ValidarEmail(lerLinha());
        saida.WriteLine(JsonSerializer.Serialize(new { ambiente = "Production", servidor = alvo.Servidor,
            banco = alvo.Banco, operacao = "criar-primeiro-admin", email }));
        saida.Write("Digite o nome exato do banco para confirmar: ");
        if (!string.Equals(lerLinha(), alvo.Banco, StringComparison.Ordinal))
            throw new RecusaBootstrap("Confirmação recusada. Nenhuma escrita foi realizada.");

        saida.Write("Senha inicial: ");
        var senha = lerSenha(ct);
        saida.Write("Repita a senha inicial: ");
        if (!string.Equals(senha, lerSenha(ct), StringComparison.Ordinal))
            throw new RecusaBootstrap("As senhas informadas divergem.");

        var resultado = await provisionamento.CriarAsync(email, senha, ct);
        saida.WriteLine(JsonSerializer.Serialize(new
        {
            utc = DateTimeOffset.UtcNow,
            operacao = "criar-primeiro-admin",
            ambiente = "Production",
            servidor = resultado.Alvo.Servidor,
            banco = resultado.Alvo.Banco,
            principalSql = resultado.Alvo.Operador,
            resultado = resultado.Estado,
            usuarioId = resultado.Usuario
        }));
        return resultado.Estado is "criado" or "ja-existe" ? 0 : 2;
    }

    internal static string LerSenha(CancellationToken ct)
    {
        if (Console.IsInputRedirected)
            throw new RecusaBootstrap("A senha exige um terminal interativo com entrada protegida.");
        var caracteres = new char[1024];
        var tamanho = 0;
        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var tecla = Console.ReadKey(intercept: true);
                if (tecla.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return new string(caracteres, 0, tamanho);
                }
                if (tecla.Key == ConsoleKey.Backspace)
                {
                    if (tamanho > 0) caracteres[--tamanho] = '\0';
                }
                else if (!char.IsControl(tecla.KeyChar))
                {
                    if (tamanho == caracteres.Length)
                        throw new RecusaBootstrap("A entrada protegida excedeu o limite do terminal.");
                    caracteres[tamanho++] = tecla.KeyChar;
                }
            }
        }
        finally
        {
            Array.Clear(caracteres);
        }
    }
}
