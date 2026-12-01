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
| `xaquiamunidb.database.windows.net` (`xaquiamunidb`) | Azure SQL Server | Servir a conexão ao banco da aplicação | Dependência SQL da homologação; produção futura exige alvo separado | Banco `XaquiamuniDB`, firewall, autenticação, principal de execução e rede do App Service | Nome do servidor e firewall com 13 IPs de saída reportados | Regras/IPs atuais, bancos associados, acesso efetivo, principal usado pela aplicação e possibilidade de o servidor atender produção |
| `XaquiamuniDB` | Azure SQL Database | Persistência da aplicação | Homologação inicial somente; não usar em produção nem como banco de testes | SQL Server, schema/migrations, autenticação, firewall e identidade/principal SQL | Nome do banco e usuário externo `AppWebXaquiamuni` com `db_datareader`/`db_datawriter` reportados. Consulta somente de leitura no portal reportada pelo responsável: zero tabelas de usuário e `__EFMigrationsHistory` ausente naquele momento | Conexão efetiva da API via Managed Identity, schema, grants efetivos, backup e estado imediatamente antes de qualquer migration autorizada |
| `xaquiamunistorage` | Storage Account StorageV2 | Armazenamento Blob da aplicação | Homologação inicial somente | Containers privados distintos para imagens e Data Protection, Managed Identity e rede | Capturas reportadas: Canada Central, Standard, LRS, Hot, provisionamento concluído, acesso anônimo desabilitado, transferência segura obrigatória, TLS mínimo 1.2, soft delete de blobs/containers por 7 dias, versionamento desabilitado, acesso por chave habilitado, rede pública para todas as redes e nenhum Private Endpoint; containers e RBAC detalhados abaixo | Conteúdo e uso atual dos blobs, correspondência integral dos Object IDs, atribuições herdadas e conectividade/acesso efetivos da aplicação |
| `xaquiamuni-keyvault` | Azure Key Vault | Segredos e chave de proteção de Data Protection da homologação | Homologação inicial somente; sem reutilizar material de produção | `AppWebXaquiamuni`, Managed Identity, key URI, RBAC e rede | Nome, chave e role `Key Vault Crypto Service Encryption User` reportados pelo responsável; detalhes na seção da tarefa 2.3 | Correspondência integral do Object ID, leitura de secrets para referências do App Service, acesso efetivo, rotação e segregação dos segredos |
| Identidade SystemAssigned de `AppWebXaquiamuni` | Identidade gerenciada vinculada ao App Service | Acesso sem credenciais a SQL, Blob e Key Vault | Homologação inicial somente | App Service, principal no Entra ID e atribuições RBAC/SQL | Habilitação reportada; atribuições Blob e Key Vault com nome e parte visível do Object ID coincidentes nas capturas | Comparação integral dos Object IDs; mapeamento SQL e permissões efetivas em execução |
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

### Evidências das tarefas 2.4 e 2.5 — Blob Storage e RBAC

As observações abaixo foram verificadas manualmente pelo responsável no portal e fornecidas nesta tarefa. Não houve consulta direta ao Azure nesta sessão.

| Item | Evidência reportada | Limite |
| --- | --- | --- |
| Storage Account | `xaquiamunistorage`, StorageV2, Canada Central, Standard, LRS, Hot; provisionamento com êxito | Configurações reportadas por captura, sem verificação em tempo real nesta sessão |
| Segurança do Blob | Acesso anônimo desabilitado; transferência segura obrigatória; TLS mínimo 1.2 | Não comprova acesso autenticado pela API |
| Recuperação e credenciais | Soft delete de blobs e containers por 7 dias; versionamento desabilitado; acesso por chave da conta habilitado | Não impede a aplicação de funcionar com Managed Identity; recuperação fica limitada e o uso de chaves da conta deve ser evitado |
| Rede | Endpoint público habilitado para todas as redes; sem firewall e sem Private Endpoint | Compatível com chamadas HTTPS públicas do App Service F1; conectividade real ainda não testada |
| `data-protection` | Container existente, privado e disponível | O arquivo de key ring não foi testado; o provedor cria/persiste o blob quando a aplicação o inicializa |
| `product-images` | Container existente, privado e disponível | Upload, leitura e exclusão pela aplicação ainda não testados |
| `$logs` | Container existente e privado | Não é usado pelo código da aplicação e não precisa de role de dados para esta integração |
| RBAC Blob | `Storage Blob Data Contributor` para a identidade gerenciada `AppWebXaquiamuni`, atribuído separadamente no escopo de cada container de aplicação | Nome e parte visível do Object ID coincidem nas capturas; a comparação integral e a autorização em execução permanecem pendentes. Nenhuma role administrativa ao App Service foi identificada nas capturas |
| URI de imagens | `https://xaquiamunistorage.blob.core.windows.net/product-images` | Compatível com `ProductImages:Storage:ContainerUri` |
| URI do key ring | `https://xaquiamunistorage.blob.core.windows.net/data-protection/keys.xml` | Compatível com `DataProtection:KeyRingBlobUri`; `keys.xml` é um nome de blob válido e não precisa ser criado/enviado manualmente antes do primeiro uso |

O código não fixa nomes literais para os containers: as URIs configuradas determinam seus nomes. `ConfiguracaoArmazenamentoImagem` aceita uma URI de container com um único segmento e rejeita que ela aponte para o mesmo container configurado em `DataProtection:KeyRingBlobUri`. Para o key ring, `ProductionWebSecurity` espera uma URI Blob HTTPS com os segmentos container/blob. Ambos os clientes usam Managed Identity SystemAssigned quando não há Client ID opcional configurado. A imagem pública continua sendo entregue pela API, que verifica se o produto está publicado; não há necessidade de tornar o Blob anônimo ou público.

Para esses fluxos, `Storage Blob Data Contributor` no escopo individual de cada container é a role de dados documentada para persistência Azure Blob de Data Protection e cobre as operações CRUD das imagens. A role de leitura apenas é insuficiente; Contributor de conta ou `Storage Blob Data Owner` não são necessários. O código usa Entra ID/Managed Identity e não requer chave da conta. O acesso por chave habilitado e o acesso de rede pública não são, por si sós, impedimentos funcionais para homologação: os containers permanecem privados e anônimos desabilitados. A exposição pública e o uso potencial de Shared Key devem ser revistos antes de produção; LRS, versionamento desabilitado e retenção de soft delete de 7 dias são limitações de recuperação, não impedimentos para o primeiro teste funcional.

**Pendências operacionais consolidadas para a publicação:** comparar integralmente o Object ID SystemAssigned com as atribuições de SQL, Key Vault e Blob; comprovar que o principal SQL reportado é a mesma identidade; validar rede e autorização efetivas; inicializar Data Protection para criar/persistir e depois reler o key ring; e testar readiness, upload/leitura/exclusão de imagem e recuperação após reinício. O teste de SQL continua sujeito à reconciliação da tarefa 2.7 e ao uso exclusivo de banco descartável autorizado. A configuração de secrets por Key Vault reference requer leitura de secrets, permissão distinta das roles criptográficas já observadas; essa atribuição não foi comprovada nem alterada. Nenhum conteúdo de blobs foi inspecionado.

Os critérios documentais das tarefas 2.4 e 2.5 estão registrados com as limitações acima; isso não comprova funcionamento operacional ou prontidão para produção.

### Isolamento necessário

| Dimensão | Homologação inicial com os recursos existentes | Produção futura | Evidência pendente / bloqueio |
| --- | --- | --- | --- |
| App Service e plano | Usar `AppWebXaquiamuni`/`XaquiamuniService` exclusivamente para homologação. O F1 não oferece slot; não há dois ambientes isolados simultâneos no mesmo App Service. | App Service e configuração de produção separados; não promover o App Service de homologação para uso misto. Uma nova alocação exige decisão e aprovação futuras. | Confirmar no portal que o App Service não atende tráfego/dados de produção e identificar qualquer uso atual. |
| SQL | `XaquiamuniDB` apenas para homologação; não usar para testes automatizados, seeds ou dados reais. A evidência de catálogo reportada encontrou zero tabelas de usuário e nenhuma `__EFMigrationsHistory` naquele momento. | Banco separado, sem compartilhar dados de homologação; `XaquiamuniDB` não será promovido para produção. | A consulta não comprova conectividade da API, permissões efetivas nem estado futuro. Validar runtime após configuração autorizada; qualquer migration exige autorização própria e procedimento revisado. |
| Blob Storage | `xaquiamunistorage` apenas para homologação; `product-images` e `data-protection` foram reportados como containers distintos, privados e disponíveis, com `Storage Blob Data Contributor` no escopo de cada container. | Storage isolado e identidade de produção separada; preferência por conta separada ou, mediante revisão, containers e RBAC estritamente isolados. | Conteúdo/uso atual, correspondência integral do Object ID e operações efetivas não confirmados. |
| Key Vault | `xaquiamuni-keyvault` destinado à homologação; secrets e chave de Data Protection não devem ser de produção. | Vault/identidade próprios ou isolamento por objeto e RBAC demonstrado e aprovado; não presumir separação por nome. | Chave, URI, escopos e conteúdo não verificados. Não compartilhar valores de secrets. |
| Data Protection | Container privado `data-protection`; URI proposta aponta para `keys.xml` e é compatível com o formato exigido pelo código. | Key ring e chave separados; nunca reutilizar ou copiar chaves entre ambientes. | A criação/leitura do blob e a recuperação do key ring pela aplicação ainda não foram testadas. |
| Managed Identity | SystemAssigned do App Service; roles específicas para Key Vault e containers Blob foram observadas nas capturas. | Identidade distinta e RBAC de produção próprio; não compartilhar a identidade da homologação. | Comparação integral dos Object IDs, mapeamento SQL e permissões efetivas ainda pendentes. |
| Configuração da aplicação | Settings e referências de secrets apenas para homologação; host permitido e URLs devem ser os padrões efetivos. Não usar valores ou endpoints de produção. Não presumir o `ASPNETCORE_ENVIRONMENT` correto sem validar o bootstrap. | Settings/secrets próprios de produção, com fronteiras de acesso independentes. | Lista efetiva, ambiente .NET, SQL auth, `AllowedHosts`, origem, workers e referências do Key Vault não foram verificados. |
| Workers e e-mail | Conectar somente ao banco de homologação. Manter workers desativados até testar com dados sintéticos e destino de e-mail seguro; não enviar para clientes. F1 pode atrasar ou interromper jobs. | Workers e sender independentes, com observabilidade e política de continuidade. | Flags/execução atuais e destino Resend não confirmados; limite operacional do F1 precisa de medição posterior. |
| Dados de clientes | Somente dados sintéticos. Não copiar dados reais, pedidos, comprovantes ou imagens pessoais para homologação. | Dados reais somente no ambiente de produção, com controles próprios. | Não há declaração comprovável sobre conteúdo atual de SQL/Blob nem tratamento/backups. Não consultar SQL nesta etapa. |

**Conclusão de isolamento:** o conjunto existente fica designado apenas como **alvo pretendido** para homologação. `XaquiamuniDB` não será reutilizado nem promovido para produção; um banco separado será necessário e dependerá de planejamento e aprovação futuros. A evidência de catálogo Azure é apenas uma observação pontual e não demonstra conexão da API ou prontidão. Todos os bancos locais preexistentes permanecem protegidos. Sem slots no F1, produção também não pode compartilhar simultaneamente o App Service; identidade, key ring, configuração e dados devem permanecer separados. Esta decisão não autoriza criar recursos nem alterar bancos.

### Evidências e delimitação SQL das tarefas 2.6 e 2.7

**Inventário local informado por consulta somente de leitura:** a instância `.\SQLEXPRESS` apresentou 30 bancos no total: 4 de sistema e 26 de usuário. Entre os de usuário, 22 tinham prefixo `Xaquiamuni_IntegrationTest_`, um tinha prefixo `Xaquiamuni_ResendTest_`, um era `XaquiamuniDev` e dois pertenciam a outros projetos. Nenhum banco foi alterado ou removido. Todos os bancos que já existiam — inclusive os com nomes de teste — permanecem protegidos; nomes ou contagens não autorizam presumir propriedade ou descartabilidade. Os nomes completos não são reproduzidos aqui para não expor identificadores de bancos não relacionados.

Essa observação atual não prova que seja o mesmo conjunto histórico dos “30 bancos” informado anteriormente. O repositório não contém listas nominais/datas que permitam mapear os 27 bancos protegidos e os 12 de origem inconclusiva aos nomes atuais. A origem histórica exata continua desconhecida; não se presume que esses conjuntos sejam locais, Azure ou equivalentes. A decisão aprovada resolve o limite operacional desta change: inventário local e `XaquiamuniDB` Azure são alvos separados; nenhum banco local preexistente será usado em gates. Testes de integração SQL continuam restritos à fixture, que cria um nome aleatório comprovadamente ausente no inventário imediatamente anterior e só pode limpar o banco criado por aquela execução.

**Azure SQL:** o responsável reportou uma consulta de catálogo somente de leitura no portal para `XaquiamuniDB`, concluída em 151 ms, com zero tabelas de usuário e ausência de `__EFMigrationsHistory`. Isso descreve o estado observado naquele momento; não comprova autenticação da API, acesso via SystemAssigned, permissões efetivas, schema compatível ou ausência de alterações posteriores. `XaquiamuniDB` é destinado somente à homologação, não aos testes automatizados nem à produção futura. O usuário externo `AppWebXaquiamuni` e as roles `db_datareader`/`db_datawriter` foram previamente reportados, mas o mapeamento exato e o uso efetivo pela API permanecem pendentes.

**Script de migrations revisado:** o artefato `XaquiamuniDB-initial-migrations-review.sql` foi regenerado com `dotnet-ef` 10.0.13, alinhado a `Microsoft.EntityFrameworkCore.Design` 10.0.13, usando script idempotente e transação por migration (sem `--no-transactions`). A contagem foi conferida: 59 IDs nos arquivos de migration e 59 no script, da `20261111054514_InitialIdentitySchema` à `20261130050701_RastrearUploadImagensAzure`, com 59 pares `BEGIN TRANSACTION`/`COMMIT`. Para compatibilidade com batches idempotentes do SQL Server, o artefato gerado recebeu wrappers `EXEC` nas seis criações de trigger que não estavam encapsuladas e nos dois backfills de `Pedidos.NumeroPublico` e `Fornecedores.UtilizadoEmCompra`; os arquivos de migration não foram alterados. Inspeção estática encontrou zero `DROP TABLE`, `DROP COLUMN`, `DELETE FROM` ou `TRUNCATE`; encontrou 20 `DROP CONSTRAINT`, 4 `DROP INDEX` e 4 `ALTER COLUMN`. Os dois backfills não alteram linhas no alvo vazio. SHA-256 do artefato revisado: `FD0C2DD3A1E91B0E512CB063F4A4D363CE4CD46DFF2CECEEF42BF957048CAD8D`.

**Validação em banco descartável (2026-12-01):** o teste específico `dotnet test server/tests/Xaquiamuni.Tests/Xaquiamuni.Tests.csproj -c Release --filter 'Category=SqlServerIntegration&FullyQualifiedName~MigrationScriptArtifactSqlServerIntegrationTests' --verbosity minimal` aplicou o script e o executou novamente somente no banco vazio criado pela fixture `SqlServerTestDatabase`. Resultado final: 1 aprovado, 0 falhas; 59 entradas em `__EFMigrationsHistory`; quantidade de tabelas estável na reexecução. A duração medida do comando foi 6,80 s. O inventário nominal local completo teve 30 bancos antes e depois (4 de sistema e 26 de usuário), nomes idênticos; a fixture limpou somente o banco descartável. Quatro tentativas anteriores falharam e foram corrigidas antes da aprovação: 23,68 s (parser do teste não reconhecia `GO` com CRLF), 12,68 s (triggers não eram primeira instrução do batch), 6,12 s (backfill `NumeroPublico` no mesmo batch da inclusão da coluna) e 6,14 s (backfill `UtilizadoEmCompra` no mesmo batch da inclusão da coluna). Em todas, os inventários completos antes/depois permaneceram iguais. Este foi somente o teste do artefato; a suíte SQL completa, backup/restauração e recuperação não foram executados. Nenhuma migration Azure, alteração de permissão ou deploy foi executado. O runtime da aplicação não recebe DDL e não aplica migrations automaticamente.

**Exceção controlada aprovada para migration:** o responsável aprovou a inicialização única do schema de `XaquiamuniDB`, exclusivamente para homologação. A exceção está formalizada em `AGENTS.md` e no TDD, sem ampliar permissões de runtime. Antes de eventual execução Azure será necessário confirmar novamente, por consulta de catálogo somente de leitura, zero tabelas de usuário e ausência de `__EFMigrationsHistory`; validar o script regenerado em banco descartável da fixture; usar uma identidade de migration separada e temporária com permissões mínimas restritas ao banco; removê-las após a execução; manter migrations automáticas desabilitadas; e obter autorização humana explícita para a execução concreta. Todos os bancos locais e demais bancos existentes continuam protegidos. Nenhuma migration Azure será executada nesta etapa.

**Estado das tarefas:** a tarefa 2.7 foi concluída pela formalização da delimitação do inventário e da exceção controlada; a origem nominal dos grupos históricos 27/12 permanece desconhecida, sem inferência de equivalência. A tarefa 2.6 permanece pendente até validar uma conexão da API em execução com a Managed Identity SystemAssigned e privilégio mínimo. A consulta do portal não substitui esse teste. Essa validação só poderá ocorrer após configuração e publicação autorizadas.

### Procedimento para eventual inicialização única no Azure

Este procedimento não foi executado e requer nova autorização humana para a ação concreta:

1. Consultar somente os catálogos do Azure SQL e registrar o inventário nominal completo de bancos antes da operação. Confirmar servidor e banco alvo `XaquiamuniDB`, zero tabelas de usuário e ausência de `__EFMigrationsHistory`; interromper se o alvo ou inventário divergir.
2. Conferir o hash e a contagem de 59 migrations do artefato revisado, e confirmar que o comando está conectado ao banco alvo, não a qualquer banco local ou compartilhado.
3. Após aprovação específica, criar uma identidade de migration temporária distinta de `AppWebXaquiamuni`, somente no banco `XaquiamuniDB`, com schema padrão `dbo`. As permissões diretas propostas a partir do script são `CREATE TABLE` no banco; `ALTER` e `REFERENCES` no schema `dbo`; e `SELECT`, `INSERT` e `UPDATE` no schema `dbo`. Não conceder `DELETE`, `db_owner` nem permissões de servidor. Essa proposta ainda não foi testada com uma identidade Azure e deve ser confirmada antes da concessão; qualquer erro de permissão interrompe a execução para revisão, sem escalada automática. A identidade de runtime não recebe DDL.
4. Executar o script uma vez com um cliente que processe `GO` (por exemplo, `sqlcmd`) e falha em erro, autenticado como a identidade temporária. Exemplo sem credenciais: `sqlcmd -S tcp:xaquiamunidb.database.windows.net,1433 -d XaquiamuniDB -G -U "<UPN-da-identidade-temporaria>" -b -i "<caminho-seguro>\XaquiamuniDB-initial-migrations-review.sql"`. Se ocorrer erro parcial, parar para diagnóstico antes de qualquer reexecução; não habilitar migrations automáticas na API.
5. Consultar o catálogo após a execução: confirmar 59 IDs esperados em `__EFMigrationsHistory`, schema completo e ausência de objetos inesperados. Repetir o inventário nominal de todos os bancos e comparar nomes e quantidade com o inventário anterior; qualquer divergência interrompe o procedimento e exige revisão.
6. Revogar as permissões e remover a identidade temporária do banco; confirmar que a Managed Identity de runtime mantém apenas seus grants previamente aprovados. A conexão operacional da API é validação separada da tarefa 2.6.

## Objetivos e não objetivos

**Objetivos**

- Planejar SPA e API sob uma única origem HTTPS, preservando `client/` e `server/` como fontes separadas e as rotas atuais.
- Definir como compor e verificar um artefato de publicação que contenha a API e o build Angular.
- Planejar CI sem deploy automático, controles de forwarded headers, configuração, isolamento de staging e critérios de homologação.
- Separar claramente configurações fornecidas, verificações locais e ações que dependem do responsável nos portais.
- Manter gates SQL/Chrome sequenciais, proteger todo banco preexistente e usar somente bancos descartáveis da fixture em testes SQL.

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

7. **Staging e recursos.** O responsável designou os recursos reportados como alvo pretendido da homologação inicial, sem nova infraestrutura ou plano pago. Isso não comprova configuração nem isolamento. `XaquiamuniDB` é somente homologação; produção futura exige banco separado. Não presumir slot no F1. Se evidências mostrarem dados, uso ou dependências incompatíveis, parar e solicitar decisão antes de qualquer uso ou criação. Testes SQL usam exclusivamente bancos descartáveis ausentes do inventário anterior; nunca `XaquiamuniDB` ou bancos locais preexistentes.

8. **CI e publicação.** Um workflow futuro pode executar restore/build/test e produzir artefato verificável, sem deploy de PR, segredos no repositório ou concorrência entre builds/testhosts no Windows. Qualquer job de deploy será separado, protegido por aprovação e fora do escopo atual.

9. **F1 e aceite.** F1 é apenas destino de homologação inicial. Limites de CPU/recursos compartilhados, ausência de slots/domínio próprio e continuidade não garantida de workers devem ser medidos/avaliados. Nenhuma homologação libera automaticamente operação comercial.

## Critérios de aceitação da arquitetura

- **SPA e rotas:** `/` e uma rota Angular profunda retornam a aplicação; assets são carregados; `/api` e `/health` não caem no fallback; rota API inexistente retorna 404; o health mantém JSON e sem cache privado indevido.
- **Artefato unificado:** publicação contém a DLL/configuração publicável da API e o build Angular correto; inicia a aplicação servindo a SPA; fontes `client/` e `server/` seguem separados; nenhuma credencial ou arquivo local indevido é incorporado.
- **CI:** build/teste e verificação do pacote são repetíveis; CI de PR não implanta nem precisa de credenciais Azure; comandos Windows que compartilham saída ou `testhost` são sequenciais.
- **Segurança:** same-origin, cookies e antiforgery passam testes; host é restrito; forwarded headers só são aceitos de fontes confirmadas e explícitas; secrets ficam em referências protegidas; SQL/Blob/Key Vault usam Managed Identity e privilégio mínimo.
- **Homologação:** alvo e dados são isolados e autorizados; health, navegação, sessão, antiforgery, imagens e e-mail são validados com dados sintéticos; layouts de 375 px e 1280 px e os seis temas públicos/modos ADMIN aplicáveis são preservados; limitações dos workers F1 são registradas. SQL e Chrome são gates distintos e sequenciais.

## Bloqueios para execução

- A designação de planejamento está registrada. O estado do catálogo Azure foi reportado como vazio naquele momento, mas a conexão da API, o schema e a autorização de runtime ainda não foram validados; não realizar migration sem autorização concreta.
- A origem histórica da divergência 30/27/12 não foi reconstruída. O responsável aprovou proteger todos os bancos locais e separar seu inventário do banco Azure; isso elimina a ambiguidade operacional sem permitir reutilizar bancos existentes em testes. A exceção para a inicialização única de `XaquiamuniDB` está formalizada e o script foi validado em descartável, mas a execução Azure requer nova confirmação de banco vazio e autorização explícita.
- Proxies de entrada confiáveis, `AllowedHosts`, comparação integral da Managed Identity/RBAC, conexão efetiva da API via Managed Identity, schema SQL, resolução de Key Vault references para secrets e conectividade operacional com Key Vault/Blob ainda precisam de validação. Containers Blob, privacidade e roles por container foram observados documentalmente, sem teste da aplicação.
- Bootstrap seguro do primeiro ADMIN segue pendente e separado do provisionador local.
- Workers de outbox, expiração e limpeza podem atrasar sob limites/reinícios F1; domínio próprio segue adiado. Esses pontos bloqueiam aceite comercial, mesmo se a homologação técnica funcionar.

## Plano incremental

1. Confirmar e documentar o isolamento e papel dos recursos já existentes, sem acessá-los ou alterá-los nesta revisão.
2. Implementar hospedagem estática/fallback e testes locais de rotas e contratos, após aprovação explícita da tarefa de implementação.
3. Compor e validar localmente publicação Angular + API, sem serviços externos ou credenciais.
4. Preparar CI de build/teste/artefato, sem publicação automática; validar os limites dos forwarded headers com configuração sintética.
5. O responsável valida configuração, permissões e alvo isolado no portal. Ações externas exigem autorização específica e não devem expor valores secretos.
6. A política foi formalizada e o script idempotente foi aplicado/reexecutado em banco descartável. Permanecem pendentes a suíte SQL, backup/restauração e os demais gates; usar somente banco descartável comprovadamente ausente do inventário e nunca direcionar testes a `XaquiamuniDB`. Executar SQL e Chrome sequencialmente. A inicialização excepcional de `XaquiamuniDB` continua condicionada à sequência e às aprovações específicas registradas acima.
7. Com autorização concreta, publicar somente para homologação no hostname padrão e verificar os critérios acima. Produção, domínio próprio e aceite comercial requerem planejamento e aprovação posteriores.

## Referências

- [PRD — limitações e planejamento](../../../docs/prd.md#limitações-e-planejamento)
- [TDD — arquitetura para publicação](../../../docs/tdd.md#arquitetura-aprovada-para-homologação-inicial)
- [README — publicação e infraestrutura](../../../README.md#-publicação-e-infraestrutura)
- [AGENTS.md](../../../AGENTS.md)
