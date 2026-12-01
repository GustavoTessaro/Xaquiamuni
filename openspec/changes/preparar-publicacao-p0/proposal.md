# Proposta: Avançar a publicação segura do Xaquiamuni

## Why

Os recursos Azure listados pelo responsável foram criados manualmente, mas sua existência não comprova integração ou prontidão para produção. O PRD e o TDD ainda tratam a publicação como pendente; é necessário converter as prioridades da F14 em uma sequência prática, separando verificações locais, ações manuais e bloqueios que impedem staging ou vendas reais.

## What Changes

- Organizar o percurso desde a validação local de Release até staging, publicação técnica e aceite comercial, mantendo o proxy Vercel `/api` para Azure App Service como arquitetura proposta no TDD.
- Tratar `Grupo_Recurso_XAQUIAMUNI`, `AppWebXaquiamuni`, `XaquiamuniService`, `xaquiamunidb`, `XaquiamuniDB` e `xaquiamunistorage` como recursos existentes conforme informado pelo responsável, sem declarar configuração, integração, schema ou acesso validados.
- Tornar explícitos os pré-requisitos Azure ainda não confirmados, incluindo identidade gerenciada, Key Vault/Data Protection, containers Blob distintos, permissões SQL, isolamento de staging e bootstrap seguro do primeiro ADMIN.
- Separar tarefas que o Copilot pode executar localmente ou preparar de ações do responsável nos portais Azure, Vercel, Registro.br e Resend.
- Preservar as regras de inventário e alvos descartáveis SQL, sequência SQL→Chrome, proteção de segredos e aprovação humana para cada ação externa ou etapa de execução.
- Manter F14.1.6.2.3 e F14.1.7 em espera; não presumir aprovados os gates de autenticação Google, manter a integração desativada em produção e não incluí-la como pré-requisito de publicação.

## Capabilities

### New Capabilities

Nenhuma. Esta change planeja configuração e operação da publicação, sem alterar comportamento de produto; `.openspec.yaml` mantém `skip_specs: true`.

### Modified Capabilities

Nenhuma.

## Impact

- O plano poderá requerer configuração de deploy da SPA (incluindo rewrite de mesma origem para `/api`), pacote de publicação da API e documentação operacional. Não há configuração `vercel.json` nem workflow/script de deploy identificado no repositório.
- A configuração em produção exige valores protegidos e recursos externos: identidade gerenciada, Key Vault e chave de Data Protection, armazenamento privado, SQL dedicado, domínio HTTPS e sender Resend. Os valores secretos não serão copiados para artefatos nem solicitados ao Copilot.
- O código de produção exige `DataProtection:KeyVaultKeyUri`; Key Vault não consta na lista de recursos reportados. Sua existência deve ser confirmada manualmente e, se ausente, provisionada pelo responsável antes de iniciar a API em Production.
- O provisionador ADMIN existente é local; o primeiro ADMIN em Azure permanece pendente no TDD. Se a publicação exigir novo comportamento de bootstrap, ele requer change OpenSpec separada e aprovação.
- O TDD prevê ensaio de migrations em staging, mas `AGENTS.md` proíbe migrations em homologação e produção. Essa divergência e o inventário SQL conhecido precisam de resolução humana antes de qualquer gate ou aplicação de schema.
- Referências: [PRD — Limitações e planejamento](../../../docs/prd.md#limitações-e-planejamento), [TDD — Arquitetura pretendida para a publicação e prioridades](../../../docs/tdd.md#arquitetura-pretendida-para-a-publicação), [TDD — Segurança e provisionamento](../../../docs/tdd.md#segurança) e [AGENTS.md](../../../AGENTS.md).
- Esta alteração revisa apenas o planejamento. Não implementa código, não acessa recursos reais, não executa gates ou migrations e não autoriza deploy.
