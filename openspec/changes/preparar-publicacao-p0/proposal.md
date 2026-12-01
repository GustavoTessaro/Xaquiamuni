# Proposta: avançar a publicação segura do Xaquiamuni

## Motivo

A publicação inicial deve seguir a arquitetura aprovada para homologação: Angular e API ASP.NET Core no mesmo Azure App Service Linux .NET 10 F1, com o hostname padrão e chamadas same-origin. A existência de recursos Azure informada pelo responsável não comprova configuração, isolamento ou integração validados.

## O que muda

- Substituir no planejamento a hospedagem separada do frontend por uma publicação unificada no App Service; manter `client/` e `server/` como fontes separadas.
- Planejar a SPA Angular servida pelo ASP.NET Core, preservando `/api`, `/health`, cookies, antiforgery e as integrações existentes com SQL, Blob Storage, Key Vault e Managed Identity.
- Atualizar PRD, TDD, README e as tarefas desta change, com critérios verificáveis para roteamento SPA, pacote publicado, CI, segurança de proxies e homologação.
- Planejar staging isolado sem depender de deployment slots do F1. Nenhum recurso será criado, excluído ou acessado durante este alinhamento.
- Manter domínio personalizado, promoção comercial e configuração de produção fora da homologação inicial; não presumir aprovação de gates, migrations ou deploy.
- Preservar os controles de inventário SQL, bancos descartáveis, execução sequencial dos gates e proteção de segredos estabelecidos em `AGENTS.md`.

## Capabilities

Nenhuma capability spec será criada ou alterada nesta change (`skip_specs: true`): PRD e TDD continuam sendo as referências normativas.

## Impacto

- Esta revisão altera somente documentos e planejamento. Não autoriza implementação, alteração de configuração, workflow, migration, acesso Azure/SQL ou deploy.
- A implementação planejada poderá afetar o pipeline de build/publicação, `Program.cs`, testes da API e um workflow de CI, sempre em tarefas futuras aprovadas.
- O App Service F1 não oferece slots de deployment nem domínio personalizado; o hostname padrão será usado na homologação. O F1 tem recursos compartilhados e limitações operacionais para workers; homologação não equivale a aceite comercial.
- Recursos reportados como existentes: App Service `AppWebXaquiamuni`, plano `XaquiamuniService`, SQL Server `xaquiamunidb`, banco `XaquiamuniDB`, Key Vault `xaquiamuni-keyvault`, Storage Account `xaquiamunistorage` e Static Web App `xaquiamuni-frontend`. Esses dados são declarações do responsável, não validações; a Static Web App não integra a arquitetura aprovada e nenhum recurso existente deve ser removido.
- Permanecem pendentes a comprovação de isolamento dos alvos de homologação, permissões e configurações Azure, schema SQL, política de migrations, proxies confiáveis, secrets, bootstrap ADMIN e comportamento de workers.
