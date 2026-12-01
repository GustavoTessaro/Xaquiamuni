# Instrucoes para agentes

Estas instrucoes valem para GitHub Copilot (agente principal), Codex (alternativa) e OpenCode (opcao adicional). O PRD e o TDD sao as referencias normativas do produto; OpenSpec complementa o planejamento e nao os substitui.

## Fontes e limites de escopo

- Antes de qualquer trabalho, consulte `docs/prd.md`, `docs/tdd.md` e o estado atual do Git. Aplique as regras de negocio e os limites tecnicos documentados; diante de conflito ou lacuna, pare e solicite decisao humana.
- Identifique a etapa vigente no TDD e nos registros recentes. Trabalhe somente no escopo explicitamente aprovado para essa etapa. Planejar, propor ou criar artefatos nao autoriza a implementacao.
- Exija aprovacao humana explicita antes de iniciar cada nova etapa. Nao presuma aprovacao por silencio, por uma aprovacao de etapa anterior ou por existir uma change OpenSpec.
- Nao iniciar a F14.1.6.2.3 nem a F14.1.7. Nao antecipar, combinar ou marcar como concluida uma etapa futura.
- Preserve funcionalidades existentes e validadas. Nao altere codigo de negocio, migrations, dependencias da aplicacao ou comportamento funcional em tarefas auxiliares de configuracao.
- Mantenha OpenSpec enxuto e rastreavel: registre apenas a mudanca aprovada e os deltas necessarios; nao copie o PRD ou TDD para `openspec/specs/`.

## Gates, bancos de dados e processos Windows

- Nunca altere ou descarte bancos preexistentes, exceto pela excecao estreita de inicializacao Azure abaixo. Antes e depois de cada gate SQL, consulte somente o catalogo, obtenha e registre o inventario nominal completo e compare os nomes e a quantidade. Se o inventario falhar, divergir ou revelar alvo inesperado, interrompa. Nao inclua credenciais, nomes de bancos ou dados pessoais no relatorio.
- Em testes de integracao SQL, use somente banco descartavel criado pela fixture daquela execucao e comprovadamente ausente no inventario imediatamente anterior. A fixture deve validar a instancia local, o nome aleatorio, a ausencia previa e a limpeza somente do banco que criou. Nunca direcione testes, seeds ou gates a bancos preexistentes, compartilhados, de demonstracao, homologacao ou producao.
- A divergencia historica “30 informados” versus “27 protegidos + 12 de origem inconclusiva” nao foi mapeada nominalmente. Em 2026-12-01, o inventario somente de leitura de `.\SQLEXPRESS` registrou 30 bancos (4 de sistema e 26 de usuario); isso nao prova que corresponda aos conjuntos historicos. Proteja todos os bancos locais encontrados e nao infira equivalencia por contagem. A divergencia historica, por si so, nao impede um gate local quando o inventario nominal atual puder ser obtido e comparado antes/depois e a fixture confirmar que seu alvo descartavel e novo; qualquer diferenca real ou impossibilidade de verificar continua bloqueando o gate.
- Excecao controlada aprovada: e permitida somente a inicializacao unica do schema de `XaquiamuniDB` no Azure, exclusivamente para homologacao e mediante autorizacao humana explicita para a execucao concreta. Antes, confirme por consulta somente de leitura que nao ha tabelas de usuario nem `__EFMigrationsHistory`; revise e valide a aplicacao e reexecucao do script em banco descartavel local da fixture; use identidade de migration separada, temporaria, com permissoes minimas restritas ao banco, e remova-as apos a execucao. Preserve todos os demais bancos existentes. A identidade de runtime nao recebe DDL e a API nunca aplica migrations automaticamente. A excecao nao permite testes/seeds no Azure, outras migrations, uso em producao ou execucao Azure sem autorizacao explicita.
- Excecao controlada de bootstrap ADMIN: e permitido somente um provisionamento inicial em `XaquiamuniDB` de homologacao pelo utilitario `Xaquiamuni.BootstrapAdmin`, apos o schema completo e o pre-voo confirmarem zero ADMIN e ausencia de conta conflitante. Exigir alvo exato, TLS verificado, autenticacao Entra interativa, confirmacao do banco, senha digitada sem eco e autorizacao humana explicita para cada `--apply`; inventariar nominalmente todos os bancos locais imediatamente antes/depois do gate SQL. A transacao pode criar somente a conta escolhida e seu papel ADMIN; nao alterar outras contas/dados, nem executar testes/seeds no Azure. Nao conceder DDL a identidade runtime, habilitar bootstrap/migrations automaticas na API ou estender a excecao a producao.
- Execute os gates SQL e Chrome em sequencia, nunca simultaneamente. No Windows, nao execute builds concorrentes nem testes que compartilhem saidas ou iniciem processos `testhost` ao mesmo tempo; aguarde o termino de cada processo antes do proximo gate.
- Registre comandos, duracao, resultado e contagens reais. Nao declare um gate aprovado se ele nao foi executado ou se faltou verificar o inventario.

## Interface, seguranca e operacao

- Preserve os seis temas publicos (Original, Natal, Black Friday, Pascoa, Ano Novo e Dia das Maes), os modos claro/escuro do ADMIN e a responsividade, inclusive os viewports de 375 px e 1280 px quando aplicaveis.
- Proteja credenciais, tokens, chaves, segredos, CPF, dados pessoais, arquivos privados e configuracoes locais. Nao os imprima, versione, envie a modelos ou servicos externos, nem os inclua em capturas ou relatorios. Nao use dados reais em fixtures.
- Nao acesse, consulte, crie, altere ou remova recursos reais da Azure (incluindo autenticacao, CLI, portal, banco, Blob Storage, App Service e deploy) sem autorizacao humana explicita para a acao concreta.

## Git e operacoes proibidas

- Nao execute `git add`, `git commit`, `git push` ou `git reset`.
- Nao execute operacoes destrutivas ou que descartem, ocultem ou reescrevam trabalho, como `git clean`, `git restore`, `git checkout`, `git stash`, rebase, exclusoes em massa ou comandos equivalentes. Nao altere de branch.
- Consultas de leitura como `git status`, `git diff` e `git log` sao permitidas. Preserve alteracoes preexistentes.

## Relatorio de encerramento

Ao concluir uma tarefa, informe detalhadamente: arquivos criados ou alterados; comandos e testes executados; resultados e contagens observadas; duracao quando medida; gates nao executados e motivo; limitacoes, divergencias e pendencias; e qualquer acao manual necessaria. Diferencie fatos verificados de inferencias e nao declare sucesso sem evidencia.
