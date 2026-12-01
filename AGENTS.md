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

- Nunca altere ou descarte bancos preexistentes. Antes e depois de cada gate que use SQL, obtenha e registre, por consulta somente de leitura ao catalogo, o inventario nominal completo das bases. Compare nomes e quantidade; se houver diferenca, impossibilidade de inventariar ou alvo inesperado, interrompa e solicite autorizacao. Nao inclua credenciais ou dados pessoais no relatorio.
- Use exclusivamente bancos descartaveis, criados pela fixture para aquela execucao e comprovadamente ausentes no inventario anterior, em testes de integracao SQL. Nunca direcione testes, migrations ou seeds a bases de desenvolvimento compartilhadas, demonstracao, homologacao ou producao.
- Ha uma divergencia documental a resolver antes de qualquer gate SQL: o usuario informou 30 bancos existentes; o TDD registra 27 bases protegidas e 12 adicionais de origem inconclusiva. Proteja todas as bases encontradas, sem presumir que uma contagem ou lista substitui a outra. Se o inventario nao puder ser reconciliado com o responsavel, nao execute o gate.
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
