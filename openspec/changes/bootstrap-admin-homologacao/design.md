# Design

## Context

Ver [proposal.md](./proposal.md) e a capability [admin-bootstrap](./specs/admin-bootstrap/spec.md). O utilitário `Xaquiamuni.BootstrapAdmin` já oferece modos `--dry-run`/`--apply`, validações de TLS, destino, schema e histórico de migrations, confirmação do banco, entrada de senha sem eco, transação serializável e lock de aplicação. Ele ainda aceita outros destinos Azure e imprime o e-mail informado durante a aplicação; esses pontos precisam ser restringidos antes do uso.

O alvo pretendido é exclusivamente o App Service de homologação e o SQL Azure `xaquiamunidb.database.windows.net` / `XaquiamuniDB`. A change não aplica migrations. O usuário autorizou preparar a change separada, mas isso não substitui autorização concreta para executar escrita no Azure após implementação e revisão.

## Goals / Non-Goals

**Goals:**

- Reutilizar e endurecer o console existente, limitando o destino ao banco de homologação nomeado.
- Permitir a criação transacional de apenas uma conta ADMIN, sem alterar contas existentes nem expor senha ou e-mail em logs.
- Separar validações automatizadas descartáveis da execução Azure única e explicitamente autorizada.

**Non-Goals:**

- Criar endpoint HTTP, alterar cadastro público, implementar login novo ou conceder DDL à identidade de runtime.
- Aplicar migrations, criar contas SQL, alterar permissões Azure/Entra, criar dados sintéticos ou modificar outros bancos.
- Resolver configuração de proxy, CPF, Resend ou publicação do App Service nesta change.

## Decisions

1. **Endurecer o console existente.** Não criar outra ferramenta nem uma rota privilegiada. O uso Azure fica restrito ao servidor e banco definidos acima; qualquer outra combinação, ambiente ou autenticação com credencial fixa é recusada. Alternativas de endpoint temporário e uso do runtime foram rejeitadas por ampliarem a superfície de ataque.
2. **Usar autenticação Entra interativa do operador.** A conexão local do operador deve declarar o servidor/banco exatos, TLS obrigatório e validação de certificado; não aceita senha SQL ou segredo na connection string. A autenticação acontece fora do código e o operador conclui qualquer prompt/MFA localmente.
3. **Manter o pré-voo somente de leitura.** Antes de escrever, validar o servidor/banco conectados, edição Azure SQL, todas as migrations esperadas aplicadas, schema dos stores compatível, zero ADMIN e ausência de conta conflitante. Divergência, ADMIN preexistente ou estado ambíguo interrompe a execução.
4. **Limitar a escrita a uma identidade e seu papel.** `--apply` exige confirmação textual do nome do banco, captura a senha sem eco e cria usuário e associação ADMIN em transação serializável, com lock para concorrência. A senha e o e-mail não são incluídos em logs. Não há migração, seed comercial ou atualização de outra conta.
5. **Manter gates separados.** Testes de integração usam somente banco descartável novo da fixture, com inventário nominal antes/depois. A operação Azure é um gate independente: inventário nominal imediatamente antes e depois; verificar novamente o alvo e o pré-voo; executar uma vez somente após autorização concreta. SQL e Chrome nunca são concorrentes.
6. **Falha e resultado incerto param a operação.** Falha antes do commit deve deixar a transação sem alterações. Em perda de resposta ou estado incerto após commit, não repetir `--apply` às cegas: executar o pré-voo e reconciliar o estado antes de qualquer nova autorização. Não automatizar exclusão ou rollback de uma conta já confirmada.

## Risks / Trade-offs

- **A identidade Entra do operador pode ter permissões mais amplas que o mínimo de DML.** Não adicionar grants; restringir o código ao alvo exato, a uma conta e a uma única operação aprovada, e registrar somente resultado não sensível.
- **Falha ou desconexão durante o commit pode deixar o resultado incerto.** Preservar transação e lock, parar e exigir leitura de estado antes de tentar novamente.
- **Schema desatualizado ou permissões insuficientes impedem a criação.** Falhar fechado; não executar migrations nem conceder permissões como fallback.

## Migration Plan

1. Revisar e testar as alterações do console exclusivamente em banco descartável criado pela fixture; obter e comparar inventários nominais completos antes/depois do gate.
2. Atualizar `AGENTS.md` e TDD para documentar a exceção única de bootstrap, sem substituir a exceção de migration nem liberar seeds ou testes Azure.
3. Após revisão/aprovação do código, a operadora executa inventário somente de leitura, valida o `--dry-run` e solicita autorização concreta antes do `--apply` no alvo exato.
4. Após a execução autorizada, repetir o inventário e o pré-voo; interromper diante de qualquer divergência. Não remover a conta automaticamente.

## Open Questions

Nenhuma decisão de implementação está pendente. A autorização concreta para a escrita Azure e as evidências de inventário continuam sendo gates operacionais, não decisões deste design.
