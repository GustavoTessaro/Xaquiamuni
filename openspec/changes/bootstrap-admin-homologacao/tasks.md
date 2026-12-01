# Tasks

## 1. Endurecer a ferramenta de bootstrap

- [x] 1.1 Restringir `DestinoBootstrap` ao servidor `xaquiamunidb.database.windows.net` e banco `XaquiamuniDB`, exigir autenticação Entra interativa, TLS verificado e recusar senha/usuário SQL; adicionar testes para host, banco e autenticação inválidos e confirmar que os destinos locais/de teste continuam protegidos.
- [x] 1.2 Remover e-mail e quaisquer credenciais da saída do console; manter senha sem eco e erro genérico sem detalhes sensíveis; adicionar teste que verifica a ausência de e-mail e senha em toda saída normal e de falha.
- [x] 1.3 Preservar a validação do schema/histórico completo, estado de zero ADMIN, recusa de conta conflitante, transação serializável, lock e idempotência; executar `BootstrapAdminSqlServerIntegrationTests` somente na fixture descartável, com inventário nominal local completo antes/depois, usando `XAQUIAMUNI_RUN_SQLSERVER_INTEGRATION=1`, removendo a variável ao terminar. SQL deve terminar antes de qualquer gate Chrome.

## 2. Formalizar a exceção operacional estreita

- [x] 2.1 Atualizar `AGENTS.md` e `docs/tdd.md` para permitir somente um bootstrap de ADMIN em `XaquiamuniDB` de homologação, sem ampliar a exceção de migration, permitir seeds/testes Azure, alterar outros bancos ou conceder DDL/runtime; validar a documentação e manter a produção fora do escopo.

## 3. Executar o gate autorizado de homologação

- [ ] 3.1 Após a inicialização aprovada das 59 migrations e a revisão do código, obter inventário nominal completo do servidor SQL imediatamente antes e depois do pré-voo, validar servidor/banco/schema, zero ADMIN e ausência de conta conflitante por `--dry-run`; não escrever se qualquer condição divergir e não incluir nomes de bancos ou dados pessoais no relatório.
- [ ] 3.2 Somente após autorização humana concreta para a escrita, executar uma vez `--apply` no alvo exato, com a operadora informando e confirmando a conta e a senha em terminal local protegido; obter inventário nominal completo imediatamente antes/depois, verificar exatamente um ADMIN e ausência de alterações em outras contas/tabelas e interromper diante de resultado incerto.

## 4. Validar o painel para a demonstração

- [ ] 4.1 Somente após encerrar os gates SQL, autenticar manualmente com a conta criada e validar o painel ADMIN no hostname aprovado, same-origin, cookies e antiforgery; não executar SQL, Chrome, build ou `testhost` simultaneamente e não registrar credenciais ou dados pessoais.
