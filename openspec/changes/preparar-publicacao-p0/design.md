# Desenho

## Contexto

O responsável aprovou a hospedagem unificada para homologação inicial: Angular e API ASP.NET Core no mesmo Azure App Service Linux .NET 10 F1, usando o hostname padrão e a mesma origem HTTPS. A decisão substitui o desenho anterior de hospedagem separada do frontend. A change mantém as duas tarefas locais já aprovadas (2/24); suas evidências permanecem em `tasks.md`.

O responsável informou a existência de `Grupo_Recurso_XAQUIAMUNI`, App Service `AppWebXaquiamuni`, plano `XaquiamuniService`, SQL Server `xaquiamunidb`, banco `XaquiamuniDB`, Key Vault `xaquiamuni-keyvault`, Storage Account `xaquiamunistorage` e Static Web App `xaquiamuni-frontend`. São informações fornecidas, não verificações independentes de configuração, isolamento, schema, integração ou acesso. A arquitetura aprovada não usa Vercel nem Static Web Apps; recursos existentes não devem ser excluídos.

O frontend já usa URLs relativas `/api`; a autenticação depende de cookies e antiforgery. O build Angular gera `client/dist/xaquiamuni/browser`. O startup de produção exige configuração explícita de host, segurança de proxies, SQL, Data Protection, armazenamento, e-mail e workers. A aplicação atualmente não publica a SPA a partir do artefato da API. O App Service F1 não oferece deployment slots nem domínio personalizado; limites de recursos compartilhados e continuidade dos workers impedem tratar a homologação como aceite comercial.

## Designação de ambientes e inventário Azure reportado

Por instrução explícita do responsável em 2026-12-01, os recursos existentes abaixo ficam **designados como alvo pretendido da homologação inicial**, sem contratação de plano pago nem criação de infraestrutura. **Nenhum deles fica designado para produção.** Esta é uma decisão de planejamento baseada em relatos do responsável, não uma confirmação de estado do portal. A documentação anterior também registra capturas mencionadas pelo responsável; elas não estão disponíveis para revalidação nesta sessão. Não houve acesso ao portal, Azure CLI ou SQL.

| Nome | Tipo | Finalidade | Ambiente pretendido | Dependências | Evidência disponível | Configuração ainda não verificada |
| --- | --- | --- | --- | --- | --- | --- |
| `Grupo_Recurso_XAQUIAMUNI` | Resource group | Agrupar recursos Azure informados | Escopo da homologação; não é, por si só, uma fronteira de isolamento | Assinatura, região e recursos membros | Nome reportado pelo responsável em F14 e registrado na change | Associação real dos recursos, políticas, região, RBAC e se o grupo também contém recursos de produção |
| `XaquiamuniService` | App Service Plan | Hospedar o App Service F1 | Homologação inicial | `AppWebXaquiamuni`, SKU, região e quotas | Nome e plano F1 reportados pelo responsável | Associação efetiva, região, quotas e outros aplicativos no plano |
| `AppWebXaquiamuni` | Azure App Service | Hospedar a API e a SPA unificadas | Homologação inicial somente; não compartilhar com produção | App Service Plan, build/pacote, hostname, settings, Managed Identity, SQL, Blob, Key Vault e serviços habilitados | Capturas do portal relatadas pelo responsável: Linux, .NET 10 LTS, plano `XaquiamuniService` F1, Canada Central, SystemAssigned, hostname padrão e HTTPS Only habilitado; detalhes complementares registrados abaixo. Sem nova verificação em tempo real nesta tarefa | Ambiente ASP.NET Core efetivo em execução, causa do status `Problemas Detectados`, tráfego/uso atual, restrições de acesso, runtime efetivamente implantado e vínculo do plano além do informado |
| `xaquiamunidb.database.windows.net` (`xaquiamunidb`) | Azure SQL Server | Servir a conexão ao banco da aplicação | Dependência SQL da homologação, sem designação para produção | Banco `XaquiamuniDB`, firewall, autenticação, principal de execução e rede do App Service | Nome do servidor e firewall com 13 IPs de saída reportados | Regras/IPs atuais, bancos associados, acesso efetivo, principal usado pela aplicação e possibilidade de o servidor atender produção |
| `XaquiamuniDB` | Azure SQL Database | Persistência da aplicação | Homologação inicial somente; dados sintéticos, sem clientes reais | SQL Server, schema/migrations, autenticação, firewall e identidade/principal SQL | Nome do banco reportado; usuário externo `AppWebXaquiamuni` com `db_datareader` e `db_datawriter` foi reportado | Conteúdo/classificação dos dados, schema, migrations aplicadas, mapeamento do principal para Managed Identity, permissões efetivas, backup e uso atual. Não consultar até reconciliar a política/inventário SQL |
| `xaquiamunistorage` | Storage Account | Armazenamento Blob da aplicação | Homologação inicial somente | Containers privados distintos para imagens e Data Protection, Managed Identity, rede e Key Vault | Canada Central, Standard, LRS e Hot foram reportados pelo responsável | Containers existentes, conteúdo, configuração de rede, RBAC, criptografia e se há dados/imagens de produção |
| `xaquiamuni-keyvault` | Azure Key Vault | Segredos e chave de proteção de Data Protection da homologação | Homologação inicial somente; sem reutilizar material de produção | `AppWebXaquiamuni`, Managed Identity, key URI, RBAC/policies e rede | Nome do Key Vault reportado pelo responsável | Existência/estado da chave necessária, URI, identidade autorizada, escopo de RBAC, rotação e segregação dos segredos |
| Identidade SystemAssigned de `AppWebXaquiamuni` | Identidade gerenciada vinculada ao App Service | Acesso sem credenciais a SQL, Blob e Key Vault | Homologação inicial somente | App Service, principal no Entra ID e atribuições RBAC/SQL | Habilitação reportada pelo responsável | Principal efetivo, mapeamento no SQL, escopos/roles reais, permissões excedentes e uso por outros ambientes |
| `xaquiamuni-frontend` | Azure Static Web App Free | Recurso frontend provisionado anteriormente | Fora da arquitetura unificada; não usar nem excluir nesta change | Configuração própria do Static Web App | Nome e plano Free reportados anteriormente pelo responsável | Estado, vínculo a repositório, domínio e uso atual |
| Regra de firewall SQL | Configuração de rede, não recurso independente | Permitir a saída do App Service até o SQL Server | Acesso da homologação, a confirmar | Lista efetiva de egress IPs, firewall e alvo SQL | Responsável reportou 13 IPs atuais cadastrados; os valores não são reproduzidos | Lista atual, regra correspondente ao App Service correto, atualização/rotação e restrição efetiva |
| Principal SQL `AppWebXaquiamuni` | Usuário/principal no banco, não recurso Azure independente | Acesso de runtime ao `XaquiamuniDB` | Homologação, se confirmado; não reutilizar em produção sem avaliação | Entra ID/Managed Identity ou credencial SQL, usuário no banco e roles | Criação como usuário externo e roles `db_datareader`/`db_datawriter` reportadas | Identidade exata associada, método de autenticação usado pela API, grants efetivos e se há privilégios adicionais |

### Evidências e verificações da tarefa 2.2

As evidências abaixo foram fornecidas pelo responsável a partir de capturas do portal em 2026-12-01. São observações estáticas, não uma nova consulta em tempo real nem um teste da aplicação.

| Propriedade | Evidência reportada |
| --- | --- |
| SO, stack e plano | Linux; .NET 10 (LTS); App Service Plan `XaquiamuniService` Free F1; Canada Central; uma instância; modelo de publicação Código; canal de lançamento Padrão |
| Hostname/HTTPS | Default hostname: `appwebxaquiamuni-fpb2c9g8duanevg8.canadacentral-01.azurewebsites.net`; HTTPS Only habilitado |
| TLS e autenticação administrativa | TLS mínimo de entrada 1.2 e SCM 1.2; autenticação básica SCM e FTP desabilitada; FTP somente FTPS |
| Outras opções gerais | SSH habilitado; afinidade de sessão e depuração remota desabilitadas; Health Check não configurado |
| Slots e Always On | O plano F1 não oferece deployment slots nem Always On; o portal informa que Always On exige Básico ou superior |
| Inicialização e implantação | Comando de inicialização customizado vazio; última implantação indicada como nenhuma |
| Estado do runtime | Portal mostra `Problemas Detectados`. A causa não foi fornecida e não é inferida nesta documentação |
| Variáveis/configuração | Lista de configurações de aplicativo vazia; lista de cadeias de conexão vazia; `ASPNETCORE_ENVIRONMENT` não configurada explicitamente nas configurações de aplicativo |

A ausência explícita de `ASPNETCORE_ENVIRONMENT` nas configurações do portal **não comprova qual ambiente ASP.NET Core a aplicação efetivamente usaria em execução**. Nenhuma inicialização ou chamada à aplicação foi feita para verificá-lo. A tarefa 2.2 registra a configuração observada, não valida health, integração SQL, schema/migrations, Storage, Key Vault, workers ou prontidão para publicação.

**Impacto potencial de Always On:** como o F1 não o disponibiliza, o processo do App Service pode não permanecer continuamente ativo em períodos ociosos ou após reinícios. Workers hospedados no processo — expiração de pedidos, outbox/e-mail e limpeza de imagens — podem atrasar ou deixar trabalho pendente até o processo voltar. Isso é risco operacional, não evidência de falha observada; a execução dos workers não foi testada. Não foi feita alteração de configuração.

Todos os critérios documentais da tarefa 2.2 estão registrados: Linux/.NET 10/F1, hostname padrão HTTPS, região, settings de runtime reportados e limitação de slots. O status `Problemas Detectados`, o Health Check não configurado e a ausência de app settings são mantidos como avisos/pendências, sem serem tratados como causa diagnosticada ou como validação da aplicação.

### Evidências da tarefa 2.3 — Key Vault e Data Protection

As observações abaixo foram verificadas manualmente pelo responsável no portal e fornecidas nesta tarefa. Não houve consulta direta ao Azure nesta sessão.

| Área | Evidência reportada | Limite da evidência |
| --- | --- | --- |
| Key Vault | `xaquiamuni-keyvault`, Canada Central, com modelo de autorização Azure RBAC | A configuração foi reportada; não foi reconsultada nesta sessão |
| Chave de Data Protection | `xaquiamuni-data-protection`, RSA 2048 bits; uma versão habilitada; sem datas de ativação ou expiração; Encrypt, Decrypt, Sign, Verify, Wrap Key e Unwrap Key habilitados | Não comprova uso pela aplicação nem retenção/recuperação efetiva |
| Rotação | Rotação automática desabilitada | A política futura e a preservação das versões antigas ainda precisam ser definidas |
| Identidade e RBAC | `AppWebXaquiamuni` tem Managed Identity SystemAssigned; no IAM do Key Vault foi observada a role `Key Vault Crypto Service Encryption User`, membro do tipo identidade gerenciada, escopo “este recurso” (Key Vault), sem condições | A correspondência exata entre os Object IDs da identidade do App Service e do membro da atribuição não foi comprovada |
| Rede | Acesso público permitido de todas as redes; sem restrições de firewall e sem Private Endpoint | A compatibilidade potencial com F1 não comprova conectividade real; exposição pública deve ser revista antes de produção |

A URI versionless informada, derivada do identificador observado, é `https://xaquiamuni-keyvault.vault.azure.net/keys/xaquiamuni-data-protection`. Ela corresponde ao formato exigido por `ProductionWebSecurity`: HTTPS, endpoint `vault.azure.net` e caminho `keys/{nome-da-chave}`, sem versão, query ou fragmento. A aplicação usa `ManagedIdentityCredential` e, sem `DataProtection:ManagedIdentityClientId`, seleciona a identidade SystemAssigned. O código também exige `DataProtection:KeyRingBlobUri`: o key ring é persistido no Blob e protegido com a chave do Key Vault. A URI informada não comprova conectividade, autorização efetiva ou operações criptográficas pela aplicação.

**Pendências operacionais:** confirmar que o Object ID da atribuição corresponde exatamente à identidade SystemAssigned do App Service; validar conectividade real e compatibilidade efetiva da role com Data Protection; revisar a exposição pública do Key Vault antes de produção; definir a política futura de rotação e preservar versões antigas enquanto forem necessárias para descriptografar o key ring. Nenhum segredo ou material criptográfico foi registrado e nenhuma configuração foi alterada. Os critérios documentais da tarefa 2.3 estão registrados; isso não comprova a integração operacional nem prontidão para publicação.

### Isolamento necessário

| Dimensão | Homologação inicial com os recursos existentes | Produção futura | Evidência pendente / bloqueio |
| --- | --- | --- | --- |
| App Service e plano | Usar `AppWebXaquiamuni`/`XaquiamuniService` exclusivamente para homologação. O F1 não oferece slot; não há dois ambientes isolados simultâneos no mesmo App Service. | App Service e configuração de produção separados; não promover o App Service de homologação para uso misto. Uma nova alocação exige decisão e aprovação futuras. | Confirmar no portal que o App Service não atende tráfego/dados de produção e identificar qualquer uso atual. |
| SQL | `XaquiamuniDB` apenas para homologação, sem dados reais. Não executar testes, seeds ou migrations nesta etapa. | Banco separado, sem compartilhar dados de homologação. Não há destino de produção designado. | Não há evidência de que o banco esteja vazio, sintético ou sem uso de produção. Resolver a divergência do inventário e a política de migrations antes de qualquer consulta/gate. |
| Blob Storage | `xaquiamunistorage` apenas para homologação; exigir containers privados distintos para imagens e key ring. Não criar containers sob esta autorização. | Storage isolado e identidade de produção separada; preferência por conta separada ou, mediante revisão, containers e RBAC estritamente isolados. | Containers e conteúdos não confirmados. Se não existirem containers adequados, homologação fica bloqueada até nova autorização. |
| Key Vault | `xaquiamuni-keyvault` destinado à homologação; secrets e chave de Data Protection não devem ser de produção. | Vault/identidade próprios ou isolamento por objeto e RBAC demonstrado e aprovado; não presumir separação por nome. | Chave, URI, escopos e conteúdo não verificados. Não compartilhar valores de secrets. |
| Data Protection | Key ring e chave exclusivos da homologação, em armazenamento privado separado do container de imagens. | Key ring e chave separados; nunca reutilizar ou copiar chaves entre ambientes. | Não há evidência de key ring, containers ou chave configurados. |
| Managed Identity | SystemAssigned do App Service com privilégio mínimo apenas para recursos de homologação. | Identidade distinta e RBAC de produção próprio; não compartilhar a identidade da homologação. | Habilitação foi reportada; principal, mapeamento SQL e RBAC não foram verificados. |
| Configuração da aplicação | Settings e referências de secrets apenas para homologação; host permitido e URLs devem ser os padrões efetivos. Não usar valores ou endpoints de produção. Não presumir o `ASPNETCORE_ENVIRONMENT` correto sem validar o bootstrap. | Settings/secrets próprios de produção, com fronteiras de acesso independentes. | Lista efetiva, ambiente .NET, SQL auth, `AllowedHosts`, origem, workers e referências do Key Vault não foram verificados. |
| Workers e e-mail | Conectar somente ao banco de homologação. Manter workers desativados até testar com dados sintéticos e destino de e-mail seguro; não enviar para clientes. F1 pode atrasar ou interromper jobs. | Workers e sender independentes, com observabilidade e política de continuidade. | Flags/execução atuais e destino Resend não confirmados; limite operacional do F1 precisa de medição posterior. |
| Dados de clientes | Somente dados sintéticos. Não copiar dados reais, pedidos, comprovantes ou imagens pessoais para homologação. | Dados reais somente no ambiente de produção, com controles próprios. | Não há declaração comprovável sobre conteúdo atual de SQL/Blob nem tratamento/backups. Não consultar SQL nesta etapa. |

**Conclusão de isolamento:** o conjunto existente fica designado apenas como **alvo pretendido** para homologação. Essa decisão não demonstra que o App Service, banco, Blob ou Key Vault estejam vazios, exclusivos ou isolados. Sem slots no F1, produção não pode compartilhar simultaneamente o App Service; recomenda-se também não compartilhar banco, identidade, key ring, configuração ou dados. A direção futura de produção requer ambiente independente e aprovação específica. Esta tarefa não autoriza criar esses recursos.

## Objetivos e não objetivos

**Objetivos**

- Planejar SPA e API sob uma única origem HTTPS, preservando `client/` e `server/` como fontes separadas e as rotas atuais.
- Definir como compor e verificar um artefato de publicação que contenha a API e o build Angular.
- Planejar CI sem deploy automático, controles de forwarded headers, configuração, isolamento de staging e critérios de homologação.
- Separar claramente configurações fornecidas, verificações locais e ações que dependem do responsável nos portais.
- Manter gates SQL/Chrome sequenciais e bloquear SQL/migrations até a reconciliação exigida por `AGENTS.md`.

**Não objetivos**

- Implementar código, testes, configurações ou workflow nesta revisão documental.
- Acessar ou modificar Azure, SQL, Vercel, Static Web Apps ou Registro.br; criar/excluir recursos; executar migrations, seeds, gates ou deploy.
- Configurar domínio personalizado, contratar plano pago, ativar operação comercial ou iniciar F14.1.6.2.3/F14.1.7.
- Tratar existência de recursos ou relatos de gates/aprovações sem evidência como validação.

## Decisões

1. **Hospedagem e origem.** A homologação inicial usa `AppWebXaquiamuni` no plano F1 e o hostname HTTPS padrão do App Service. Frontend e API compartilham origem; chamadas Angular permanecem relativas a `/api`, sem proxy externo, Vercel, Static Web Apps ou CORS como mecanismo de roteamento. Domínio próprio fica adiado.

2. **SPA servida pela API.** O build de produção do Angular será incluído no conteúdo publicado da API, servido como arquivos estáticos pelo ASP.NET Core. Os fontes continuam separados em `client/` e `server/`; a saída gerada não será versionada como fonte. O fallback deve atender `/` e rotas Angular, sem capturar `/api` ou `/health`.

3. **Contratos HTTP e cache.** `/api` conserva métodos, autenticação e autorização existentes; rotas `/api` desconhecidas continuam retornando 404 da API, não `index.html`. `/health` e as rotas de health existentes preservam seus contratos e nunca recebem fallback SPA. Respostas privadas continuam `no-store`; assets versionados podem usar cache longo, enquanto `index.html` deve revalidar para evitar servir referências de build antigas.

4. **Forwarded headers.** Configurar somente `X-Forwarded-For` e `X-Forwarded-Proto` conforme a política já aplicada por `ProductionWebSecurity`. Confiar apenas em proxies/redes explicitamente permitidos e confirmados para o App Service; não usar curingas, confiar em qualquer proxy ou habilitar `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. As faixas publicadas pela plataforma são apenas uma hipótese para validação autorizada em staging; não são os IPs de saída do App Service usados no firewall SQL. Sem confirmação do peer real, a publicação fica bloqueada.

5. **Cookies e antiforgery.** Same-origin preserva o cookie `__Host-`, `Secure`, `HttpOnly`, `SameSite=Lax` e o fluxo antiforgery existente. A implementação não deve relaxar atributos, habilitar CORS indiscriminado ou mudar contratos de autenticação para servir a SPA.

6. **Dependências e segredos.** SQL, Blob Storage, Key Vault, Data Protection e Managed Identity permanecem no desenho. Identidades e permissões devem seguir privilégio mínimo; imagens e key ring permanecem em containers distintos e privados. Segredos são configurados pelo responsável no portal/Key Vault, nunca em Git, logs ou chat. Recursos informados não comprovam que essas integrações estejam configuradas.

7. **Staging e recursos.** O responsável designou os recursos reportados como alvo pretendido da homologação inicial, sem nova infraestrutura ou plano pago. Isso não comprova configuração nem isolamento. Não presumir slot no F1 e não compartilhar recursos com produção. Se as verificações de portal mostrarem dados, uso ou dependências incompatíveis, parar e solicitar decisão antes de qualquer uso ou criação. Não executar testes contra `XaquiamuniDB` até concluir a reconciliação SQL e confirmar o alvo autorizado.

8. **CI e publicação.** Um workflow futuro pode executar restore/build/test e produzir artefato verificável, sem deploy de PR, segredos no repositório ou concorrência entre builds/testhosts no Windows. Qualquer job de deploy será separado, protegido por aprovação e fora do escopo atual.

9. **F1 e aceite.** F1 é apenas destino de homologação inicial. Limites de CPU/recursos compartilhados, ausência de slots/domínio próprio e continuidade não garantida de workers devem ser medidos/avaliados. Nenhuma homologação libera automaticamente operação comercial.

## Critérios de aceitação da arquitetura

- **SPA e rotas:** `/` e uma rota Angular profunda retornam a aplicação; assets são carregados; `/api` e `/health` não caem no fallback; rota API inexistente retorna 404; o health mantém JSON e sem cache privado indevido.
- **Artefato unificado:** publicação contém a DLL/configuração publicável da API e o build Angular correto; inicia a aplicação servindo a SPA; fontes `client/` e `server/` seguem separados; nenhuma credencial ou arquivo local indevido é incorporado.
- **CI:** build/teste e verificação do pacote são repetíveis; CI de PR não implanta nem precisa de credenciais Azure; comandos Windows que compartilham saída ou `testhost` são sequenciais.
- **Segurança:** same-origin, cookies e antiforgery passam testes; host é restrito; forwarded headers só são aceitos de fontes confirmadas e explícitas; secrets ficam em referências protegidas; SQL/Blob/Key Vault usam Managed Identity e privilégio mínimo.
- **Homologação:** alvo e dados são isolados e autorizados; health, navegação, sessão, antiforgery, imagens e e-mail são validados com dados sintéticos; layouts de 375 px e 1280 px e os seis temas públicos/modos ADMIN aplicáveis são preservados; limitações dos workers F1 são registradas. SQL e Chrome são gates distintos e sequenciais.

## Bloqueios para execução

- A designação de planejamento está registrada, mas o portal ainda precisa confirmar que o App Service, o banco e as dependências não atendem produção nem contêm dados reais; sem essa confirmação, não usar o conjunto para homologação.
- O inventário conhecido permanece divergente (30 bases informadas versus 27 protegidas e 12 de origem inconclusiva). A política de migrations em ambientes reais também conflita entre `AGENTS.md` e TDD; não executar gates SQL/migrations até decisão responsável.
- Host efetivo, proxies de entrada confiáveis, `AllowedHosts`, Managed Identity/RBAC, connection string/autenticação SQL, Key Vault/chave de Data Protection, containers Blob e secrets ainda precisam de verificação.
- Bootstrap seguro do primeiro ADMIN segue pendente e separado do provisionador local.
- Workers de outbox, expiração e limpeza podem atrasar sob limites/reinícios F1; domínio próprio segue adiado. Esses pontos bloqueiam aceite comercial, mesmo se a homologação técnica funcionar.

## Plano incremental

1. Confirmar e documentar o isolamento e papel dos recursos já existentes, sem acessá-los ou alterá-los nesta revisão.
2. Implementar hospedagem estática/fallback e testes locais de rotas e contratos, após aprovação explícita da tarefa de implementação.
3. Compor e validar localmente publicação Angular + API, sem serviços externos ou credenciais.
4. Preparar CI de build/teste/artefato, sem publicação automática; validar os limites dos forwarded headers com configuração sintética.
5. O responsável valida configuração, permissões e alvo isolado no portal. Ações externas exigem autorização específica e não devem expor valores secretos.
6. Após resolver os bloqueios SQL, executar gates em bancos descartáveis e sequencialmente; validar Chrome depois dos gates SQL.
7. Com autorização concreta, publicar somente para homologação no hostname padrão e verificar os critérios acima. Produção, domínio próprio e aceite comercial requerem planejamento e aprovação posteriores.

## Referências

- [PRD — limitações e planejamento](../../../docs/prd.md#limitações-e-planejamento)
- [TDD — arquitetura para publicação](../../../docs/tdd.md#arquitetura-aprovada-para-homologação-inicial)
- [README — publicação e infraestrutura](../../../README.md#-publicação-e-infraestrutura)
- [AGENTS.md](../../../AGENTS.md)
