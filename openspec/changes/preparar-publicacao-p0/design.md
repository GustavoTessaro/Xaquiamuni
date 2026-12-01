# Desenho

## Contexto

O responsável aprovou a hospedagem unificada para homologação inicial: Angular e API ASP.NET Core no mesmo Azure App Service Linux .NET 10 F1, usando o hostname padrão e a mesma origem HTTPS. A decisão substitui o desenho anterior de hospedagem separada do frontend. A change mantém as duas tarefas locais já aprovadas (2/24); suas evidências permanecem em `tasks.md`.

O responsável informou a existência de `Grupo_Recurso_XAQUIAMUNI`, App Service `AppWebXaquiamuni`, plano `XaquiamuniService`, SQL Server `xaquiamunidb`, banco `XaquiamuniDB`, Key Vault `xaquiamuni-keyvault`, Storage Account `xaquiamunistorage` e Static Web App `xaquiamuni-frontend`. São informações fornecidas, não verificações independentes de configuração, isolamento, schema, integração ou acesso. A arquitetura aprovada não usa Vercel nem Static Web Apps; recursos existentes não devem ser excluídos.

O frontend já usa URLs relativas `/api`; a autenticação depende de cookies e antiforgery. O build Angular gera `client/dist/xaquiamuni/browser`. O startup de produção exige configuração explícita de host, segurança de proxies, SQL, Data Protection, armazenamento, e-mail e workers. A aplicação atualmente não publica a SPA a partir do artefato da API. O App Service F1 não oferece deployment slots nem domínio personalizado; limites de recursos compartilhados e continuidade dos workers impedem tratar a homologação como aceite comercial.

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

7. **Staging e recursos.** Não presumir slot no F1. Planejar isolamento com alvos de teste dedicados; se isso exigir outro App Service, banco ou recurso, somente propor a necessidade agora e aguardar autorização específica antes de criar. Não executar testes contra `XaquiamuniDB` até que seu papel, isolamento e a política SQL estejam esclarecidos.

8. **CI e publicação.** Um workflow futuro pode executar restore/build/test e produzir artefato verificável, sem deploy de PR, segredos no repositório ou concorrência entre builds/testhosts no Windows. Qualquer job de deploy será separado, protegido por aprovação e fora do escopo atual.

9. **F1 e aceite.** F1 é apenas destino de homologação inicial. Limites de CPU/recursos compartilhados, ausência de slots/domínio próprio e continuidade não garantida de workers devem ser medidos/avaliados. Nenhuma homologação libera automaticamente operação comercial.

## Critérios de aceitação da arquitetura

- **SPA e rotas:** `/` e uma rota Angular profunda retornam a aplicação; assets são carregados; `/api` e `/health` não caem no fallback; rota API inexistente retorna 404; o health mantém JSON e sem cache privado indevido.
- **Artefato unificado:** publicação contém a DLL/configuração publicável da API e o build Angular correto; inicia a aplicação servindo a SPA; fontes `client/` e `server/` seguem separados; nenhuma credencial ou arquivo local indevido é incorporado.
- **CI:** build/teste e verificação do pacote são repetíveis; CI de PR não implanta nem precisa de credenciais Azure; comandos Windows que compartilham saída ou `testhost` são sequenciais.
- **Segurança:** same-origin, cookies e antiforgery passam testes; host é restrito; forwarded headers só são aceitos de fontes confirmadas e explícitas; secrets ficam em referências protegidas; SQL/Blob/Key Vault usam Managed Identity e privilégio mínimo.
- **Homologação:** alvo e dados são isolados e autorizados; health, navegação, sessão, antiforgery, imagens e e-mail são validados com dados sintéticos; layouts de 375 px e 1280 px e os seis temas públicos/modos ADMIN aplicáveis são preservados; limitações dos workers F1 são registradas. SQL e Chrome são gates distintos e sequenciais.

## Bloqueios para execução

- A designação de recursos e banco para homologação versus produção ainda não foi comprovada; staging isolado precisa ser planejado sem assumir slots.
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
