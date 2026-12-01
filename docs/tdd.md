# TDD — Xaquiamuni Produtos Naturais

**Versão 3.8 · arquitetura de publicação aprovada para homologação inicial · implementação até a F13.2**

O [PRD](prd.md) descreve finalidade, escopo e regras do produto. Este documento registra a implementação, os ambientes locais, os resultados aceitos e a proposta de publicação. A demonstração local está validada. A homologação manual F12.8.13 foi adiada e o ambiente de produção ainda não foi publicado.

## Sumário

- [Arquitetura atual](#arquitetura-atual)
- [Tecnologias e repositório](#tecnologias-e-repositório)
- [Frontend](#frontend)
- [Backend e contratos HTTP](#backend-e-contratos-http)
- [Banco de dados e consistência comercial](#banco-de-dados-e-consistência-comercial)
- [Segurança](#segurança)
- [Integrações, workers e armazenamento](#integrações-workers-e-armazenamento)
- [Ambiente de desenvolvimento](#ambiente-de-desenvolvimento)
- [Ambiente de demonstração](#ambiente-de-demonstração)
- [Testes e homologação](#testes-e-homologação)
- [Arquitetura pretendida para a publicação](#arquitetura-pretendida-para-a-publicação)
- [Prioridades e histórico](#prioridades-e-histórico)

## Arquitetura atual

O Angular fornece a vitrine e o painel ADMIN. A SPA comunica-se por HTTP com Minimal APIs ASP.NET Core. A API compõe casos de uso e infraestrutura com injeção de dependência. A camada Aplicação define contratos e orquestra operações. Domínio mantém entidades e invariantes. Infraestrutura implementa persistência EF/SQL, Identity, armazenamento, integrações e serviços em segundo plano.

```mermaid
flowchart LR
    B["Navegador com SPA Angular"] -->|"HTTP, JSON e arquivos"| API["ASP.NET Core Minimal APIs"]
    API --> APP["Aplicação"]
    API --> INF["Infraestrutura"]
    APP --> DOM["Domínio"]
    INF --> APP
    INF --> DOM
    INF --> SQL["SQL Server"]
    INF --> FS["Filesystem de imagens"]
    INF --> CEP["ViaCEP ou provedor simulado"]
    INF --> MAIL["Resend ou e-mail em memória"]
```

No desenvolvimento, o servidor Angular encaminha `/api` para a API de loopback. Na demonstração, o host HTTPS local serve a SPA e a API na mesma origem. Os projetos `Admin` e `Api` são executáveis separados. `Admin` é um provisionador local de terminal e depende da Infraestrutura. O painel ADMIN é parte do Angular. As ferramentas e testes ficam fora da publicação da API. O executável de demonstração depende do projeto de testes para reutilizar host e fixtures isolados.

## Tecnologias e repositório

| Categoria | Versão ou configuração observada |
| --- | --- |
| Dependências Angular resolvidas | Angular 22.2.5, CLI 22.2.6, TypeScript 6.0.3, RxJS 7.8.2, Tailwind CSS 4.3.3 |
| Testes frontend | Vitest 5.1.0 e jsdom 30.1.3 |
| Backend | C# e ASP.NET Core para `net10.0`. EF Core, Identity EF e OpenAPI 10.0.13. Microsoft.Data.SqlClient 6.1.8 |
| Imagens | SkiaSharp 4.156.1 e pacote de ativos nativos Linux da mesma versão na API |
| Testes backend | xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1 e ASP.NET Core Mvc.Testing 10.0.13 |
| Ambiente observado na F13.1 | SDK .NET 10.0.103, Node.js 24.22.0 e npm 11.19.1. O manifesto declara npm 11.19.1 |
| SQL e navegador locais | SQL Server Express em `.\SQLEXPRESS` para demonstração e testes isolados. Jornadas usam Chrome real, sem versão de servidor SQL ou Chrome fixada no projeto |
| Ferramenta EF | EF CLI 10.0.9 foi observado no gate anterior com bibliotecas EF 10.0.13. Alinhamento pendente |

As versões npm resolvidas vêm do [lockfile](../client/package-lock.json). Os pacotes .NET e o alvo vêm da [solução](../server/Xaquiamuni.slnx) e dos projetos. Regras de e-commerce e fabricação pertencem ao Xaquiamuni. Não há framework de loja pronto nos manifestos.

| Caminho | Responsabilidade |
| --- | --- |
| [client/](../client) | SPA, testes, configuração Angular e assets públicos. |
| [client/src/app/](../client/src/app) | `admin/`, `public-store/`, `core/`, `shared/` e componentes de autenticação. |
| [server/src/](../server/src) | `Dominio`, `Aplicacao`, `Infraestrutura`, `Api` e `Admin`. |
| [server/tests/](../server/tests) | Testes de domínio, aplicação, HTTP/SQL e jornadas Chrome. |
| [server/tools/](../server/tools) | Executáveis de pré-voo e demonstração. |
| [scripts/](../scripts) e [docs/](.) | Operação local e documentação oficial. |

## Frontend

A SPA usa componentes standalone, rotas de vitrine e ADMIN, guards de sessão e carregamento sob demanda de componentes selecionados. Serviços compartilhados usam `HttpClient` e URLs relativas `/api`. Guards controlam a navegação. A autorização dos recursos é aplicada pela API. Header e rodapé compartilham a resolução da sessão do cliente, com revalidação quando aplicável à visibilidade da aba. Retorno após login aceita destinos locais autorizados.

Os seis temas públicos são independentes dos modos claro e escuro do ADMIN. Componentes apresentam estados vazios, carregamento e falhas. Checkout distingue alteração de oferta, indisponibilidade de PIX e resultado incerto. Vários fluxos recuperam tentativas sem duplicar operações. As verificações visuais em 375 e 1280 px foram automatizadas para as combinações registradas no aceite. A matriz humana completa permanece pendente.

O build `npm --prefix client run build -- --configuration production` gera `client/dist/xaquiamuni/browser`. O [proxy de desenvolvimento](../client/proxy.conf.json) encaminha `/api` ao HTTPS da API em `localhost:7230`. A [configuração Angular](../client/angular.json) define assets e budgets. Veja também [rotas](../client/src/app/app.routes.ts) e [configuração HTTP e XSRF](../client/src/app/app.config.ts).

## Backend e contratos HTTP

[Program.cs](../server/src/Api/Program.cs) registra grupos de Minimal APIs, DI, autenticação, autorização, rate limiting e tratamento de exceções. Os endpoints convertem contratos HTTP em comandos e consultas. Entidades e repositórios revalidam invariantes. Mutações protegidas exigem antifalsificação. Revisão, `If-Match` e `Idempotency-Key` seguem o contrato de cada operação. O OpenAPI é mapeado em desenvolvimento. `GET /health` sinaliza processo ativo e não testa SQL.

| Módulo e perfil | Endpoints representativos e finalidade |
| --- | --- |
| Visitante e autenticação | `GET /api/auth/csrf`. `POST /api/auth/{register,confirm-email,resend-confirmation-email,forgot-password,reset-password,login}`. `GET /api/auth/me` e `POST /api/auth/logout` para sessão. [AuthEndpoints](../server/src/Api/Autenticacao/AuthEndpoints.cs) |
| Minha conta · Cliente | `GET/PUT /api/clientes/me/perfil` e `GET/PUT /api/clientes/me/endereco-padrao`. `POST /api/clientes/me/seguranca/alteracao-senha` solicita link. [AuthEndpoints](../server/src/Api/Autenticacao/AuthEndpoints.cs) |
| Catálogo e loja · público | `GET /api/catalogo/categorias`, `GET /api/catalogo/produtos` e detalhe, `GET /api/cep/{cep}`, `GET /api/loja/{modalidades-entrega,contato,tema}`. [Catálogo](../server/src/Api/Catalogo/CatalogoPublicoEndpoints.cs) |
| Checkout e pedidos · Cliente | `GET/POST /api/pedidos`, `GET /api/pedidos/{id}`, `POST /api/checkout/cotacoes-entrega`, `POST /api/checkout/cotacoes-correios/{id}/revisar`, `GET /api/pedidos/{id}/pagamento`. [PedidosClienteEndpoints](../server/src/Api/Pedidos/PedidosClienteEndpoints.cs) |
| Correios · Cliente e ADMIN | Cliente consulta e solicita em `/api/cotacoes-correios` e aceita com `POST /api/cotacoes-correios/{id}/aceitar`. ADMIN consulta em `/api/admin/cotacoes-correios`, usa `POST .../{id}/propostas/previa` e `POST .../{id}/propostas`. [CotacoesCorreiosEndpoints](../server/src/Api/Pedidos/CotacoesCorreiosEndpoints.cs) |
| Sessão, pedidos e PIX · ADMIN | `POST /api/admin/auth/login`, `GET /api/admin/auth/me`, `POST /api/admin/auth/logout`. `GET /api/admin/pedidos` e detalhe. Comandos `POST` para confirmar, cancelar, preparar e atender, com `PUT .../{id}/rastreamento-postal`. `GET/PUT /api/admin/configuracoes/pix-manual`. [AdminPedidosEndpoints](../server/src/Api/Pedidos/AdminPedidosEndpoints.cs) · [PagamentoPixManualEndpoints](../server/src/Api/Pedidos/PagamentoPixManualEndpoints.cs) |
| Comprovantes · Cliente e ADMIN | Cliente envia e consulta no recurso de seu pedido. ADMIN consulta e baixa pelo grupo administrativo. Downloads de conteúdo são autenticados e privados. [ComprovantesPixEndpoints](../server/src/Api/Pedidos/ComprovantesPixEndpoints.cs) |
| Catálogo, promoções e atendimento · ADMIN | `GET/POST /api/admin/categorias` e `/api/admin/produtos`. Subrecursos de variantes, fotos e publicação. `GET/POST /api/admin/promocoes` e `/api/admin/promocoes-frete`. `GET/PUT /api/admin/loja/tema`. `GET /api/admin/loja/atendimento`, comandos para modalidades, contato, municípios e Correios. [Endpoints de catálogo](../server/src/Api/Catalogo) |
| Suprimentos e produção · ADMIN | `GET/POST` nas bases `/api/admin/fornecedores`, `/api/admin/insumos`, `/api/admin/compras-materias-primas`, `/api/admin/receitas` e `/api/admin/producao`. Estoque acabado em `/api/admin/estoque/produtos-acabados`. [Endpoints de estoque e produção](../server/src/Api/Estoque) |
| Vendas, financeiro, agenda e painel · ADMIN | `GET/POST /api/admin/vendas-externas`, recebimentos e cancelamento. `GET /api/admin/financeiro/{resumo,movimentacoes,contas-em-aberto}`, comandos de lançamentos e pagamentos. `GET/POST /api/admin/agenda` e consultas `GET /api/admin/dashboard/{operacao,estoque,agenda}`. [Vendas externas](../server/src/Api/Estoque/AdminVendasExternasEndpoints.cs) · [Financeiro](../server/src/Api/Financeiro/AdminFinanceiroEndpoints.cs) · [Agenda](../server/src/Api/Agenda/AdminAgendaEndpoints.cs) · [Dashboard](../server/src/Api/Dashboard/AdminDashboardEndpoints.cs) |

## Banco de dados e consistência comercial

O [DbContext](../server/src/Infraestrutura/Persistencia/XaquiamuniDbContext.cs) usa SQL Server. Há **59 migrations**, da `20261111054514_InitialIdentitySchema` até `20261130050701_RastrearUploadImagensAzure`, confirmadas pelos atributos `[Migration]` nos arquivos versionados e pela listagem do script idempotente. O [snapshot EF](../server/src/Infraestrutura/Persistencia/Migrations/XaquiamuniDbContextModelSnapshot.cs) está versionado. A sincronização foi verificada na F12.8.12. A F13.2 reutilizou o esquema e confirmou ausência de migrations pendentes na base limpa.

| Núcleo relacional | Relações e garantias |
| --- | --- |
| Identity | Usuário e papéis associam-se às contas. Cliente possui perfil, endereço e recursos privados. E-mail é tratado por outbox com estados e deduplicação. |
| Catálogo | Categoria agrupa produto. Produto tem variantes, características e galeria. Relações das imagens e características permanecem restritas ao produto. |
| Materiais e fabricação | Fornecedor e compra relacionam-se a componentes, formas de compra, recebimentos e entradas de insumo. Receita e versão definem insumos da variante. Ordem referencia versão e alocações. Conclusão vincula consumo e entrada de produto acabado. |
| Pedidos e caixa | Pedido agrega itens, reservas, número público e snapshots comerciais. Cotação postal tem propostas revisionadas e conversão vinculada. Comprovante e PIX confirmado têm trilhas próprias. Vendas externas e recebimentos são recursos distintos de pedidos. |

FKs, índices únicos ou filtrados, `rowversion` onde modelado e triggers de integridade protegem referências, deduplicação, versões e ledgers append-only. Transações e `sp_getapplock` coordenam recursos concorrentes. Índices e fingerprints de operações permitem replay de comandos equivalentes e rejeitam reutilização com conteúdo diferente. O resultado de uma operação concluída é recuperado mesmo após alteração da configuração que a originou. Operações manuais compensatórias preservam o evento original. SQL Server guarda quantidades-base de insumos com `decimal(18,6)`. Custo total de aquisição opcional usa `decimal(18,2)` e custo unitário `decimal(38,14)`. Valores comerciais de pedidos e caixa são tratados em centavos conforme o contrato.

```mermaid
sequenceDiagram
    participant C as Cliente
    participant A as API
    participant D as SQL Server
    participant G as ADMIN
    C->>A: Confirmar checkout ou converter cotação
    A->>D: Verificar replay, preço, elegibilidade, estoque e PIX
    alt Operação válida
        A->>D: Gravar pedido, snapshots e reserva em uma transação
        A-->>C: Pedido e instruções PIX
        G->>A: Confirmar recebimento PIX
        A->>D: Registrar confirmação e entrada financeira única
        G->>A: Executar marco de atendimento da modalidade
        A->>D: Efetuar baixa da reserva conforme o marco
    else PIX indisponível ou operação inválida
        A-->>C: Rejeição sem pedido ou reserva parcial
    end
```

A confirmação de retirada baixa na entrega presencial. Entrega própria baixa na saída e encerra no recebimento. Correios baixa ao registrar postagem. A publicação de cotação e a aceitação não reservam estoque de pedido. A conversão valida revisão, validade, disponibilidade e preços. Endereços, preços, descontos e instruções PIX persistidos ficam independentes de alterações posteriores. A compra com PIX indisponível retorna `409 pix_indisponivel` antes de criar pedido ou converter a cotação. O frontend preserva o carrinho e permite tentar novamente. Expiração e cancelamento permitido liberam reservas. A confirmação manual válida gera o lançamento uma única vez.

Compra recebida, consumo de produção e entrada do acabado preservam as respectivas trilhas de origem. A prévia de produção é revalidada ao reservar. A conclusão consome dentro das reservas, libera sobras e cria entrada de produto acabado atomicamente. Venda externa grava baixa e venda na mesma transação. Recebimentos são eventos financeiros distintos. Exclusões físicas verificam dependências e preservam históricos protegidos. Exclusão ou substituição de imagem registra intenção de limpeza durável e verifica referências que permanecem ativas.

Evidências: [migrations](../server/src/Infraestrutura/Persistencia/Migrations), [criação de pedidos](../server/src/Infraestrutura/Persistencia/EfEstoqueProdutoAcabadoRepository.Pedidos.cs), [PIX](../server/src/Infraestrutura/Persistencia/EfPagamentoPixManual.cs), [limpeza de imagens](../server/src/Infraestrutura/Imagens/LimpezaImagensProduto.cs) e [integrações](../server/tests/Xaquiamuni.Tests/Integration).

## Segurança

| Controle existente | Implementação |
| --- | --- |
| Identity e cookies | Cookie de autenticação host-only com prefixo `__Host-`, `Secure`, `HttpOnly`, `SameSite=Lax` e validade de oito horas sem renovação deslizante. Security stamp revalidado sem intervalo. |
| Roles e ownership | Policies de administração e operação exigem ADMIN. Policy de cliente exige CLIENTE. Consultas privadas verificam titularidade. `FUNCIONARIO` existe como papel, com jornada e permissões específicas pendentes. |
| CSRF e rate limiting | Token via `/api/auth/csrf`, cookie antifalsificação separado e validação de `X-XSRF-TOKEN` nas mutações protegidas. Limites por processo e políticas específicas para autenticação, e-mails e CEP. |
| Confirmação e recuperação | Confirmação com token de 24 horas e gate explícito para CLIENTE no login. Redefinição de senha usa token de uma hora e invalida sessões anteriores após sucesso. Solicitação pela conta deriva destinatário da sessão. O endereço público vem da configuração. |
| Privacidade | CPF cifrado com AES-GCM e pesquisado por fingerprint HMAC com chaves versionadas. Respostas selecionadas de sessão, pedido, PIX e comprovante recebem `no-store`. Redirecionamentos e links são validados no fluxo. |
| Arquivos e erros | Upload valida formato e conteúdo. Nomes de arquivos clientes não definem o caminho gravado. Comprovantes exigem autorização. A API trata exceções centralmente e mantém trilhas de operações críticas. |

Requisitos de produção incluem segredos fora do Git, retenção e rotação de chaves de CPF, Data Protection persistente, validação da cadeia de proxies, cache privado e limites efetivos por cliente atrás da borda. O provisionador de desenvolvimento permanece local. O utilitário dedicado `Xaquiamuni.BootstrapAdmin` tem uma exceção operacional estreita, aprovada somente para o primeiro ADMIN de homologação descrita abaixo; o bootstrap de produção e a revogação administrativa seletiva de sessões permanecem pendentes.

Identity exige senha de pelo menos 12 caracteres com maiúscula, minúscula, dígito e caractere especial. Reenvio de confirmação e recuperação têm intervalo mínimo de dois minutos e limite de cinco solicitações por conta por hora. Mensagens ativas e histórico da outbox participam da deduplicação e dos limites. A resposta genérica da recuperação pública protege a existência e elegibilidade da conta. O gate de e-mail confirmado é aplicado explicitamente a CLIENTE, com `RequireConfirmedEmail` global desabilitado.

Evidências: [autenticação](../server/src/Api/Autenticacao), [policies](../server/src/Api/Autorizacao/AuthorizationConfiguration.cs), [proteção do CPF](../server/src/Infraestrutura/Seguranca) e [provisionador local](../server/src/Admin).

## Integrações, workers e armazenamento

| Recurso | Implementação e implicação operacional |
| --- | --- |
| ViaCEP | Chamada HTTP pelo backend na configuração de produção aplicável. Demonstração e testes usam provedor determinístico. O domínio revalida elegibilidade de entrega. |
| Catálogo IBGE | Dados de referência embarcados no backend. O arquivo registra 5.571 localidades, 27 UFs, API de Localidades v1 e obtenção em 25/11/2026. Licença específica de redistribuição inconclusiva. [Catálogo](../server/src/Infraestrutura/Persistencia/MunicipiosIbge.json) |
| Resend e outbox | Sender HTTP opcional. Confirmação, reenvio e redefinição compartilham outbox SQL, leases, tentativas e tratamento de falhas. O worker precisa ser habilitado com sender configurado. Templates usam a origem pública configurada. O modo de demonstração entrega a mensagem em memória para captura pelo menu. |
| Correios e PIX | Portal oficial para consulta manual de preços, prazos e rastreamento. Postagem e código são registrados pelo ADMIN. PIX é conferido manualmente. Não há chamadas automáticas a APIs dos Correios ou do banco. |
| Expiração e limpeza | `ExpiracaoPedidosBackgroundService` processa pedidos vencidos quando habilitado. `LimpezaImagensProdutoBackgroundService` trata intenções duráveis. Parada do processo atrasa trabalhos até retomada e pode manter reservas indisponíveis por mais tempo. |
| Imagens de catálogo | `IArmazenamentoImagemProduto` é o contrato. Provedor atual usa `ProductImages:Storage:RootPath` ou a raiz padrão de dados locais, fora do webroot. SQL guarda metadados e chave opaca. Conteúdo WebP é servido pela API conforme autorização e visibilidade. |
| Comprovantes | Bytes persistidos no SQL em `varbinary(max)`. Leitura restrita ao titular e ao ADMIN conforme o endpoint, com `private, no-store`. |

Em múltiplas instâncias, cada instância precisa enxergar os mesmos objetos de imagem. Diretórios locais independentes quebram essa garantia. A publicação deve validar concorrência dos workers, recuperação após reinício, leases e limites por processo. Alerta de atraso de expiração, backlog de e-mail e falhas de limpeza é requisito operacional. Evidências: [DI](../server/src/Infraestrutura/DependencyInjection.cs), [contrato de imagens](../server/src/Aplicacao/Imagens/IArmazenamentoImagemProduto.cs), [outbox](../server/src/Infraestrutura/Outbox) e [comprovantes](../server/src/Api/Pedidos/ComprovantesPixEndpoints.cs).

## Ambiente de desenvolvimento

Usar Git, Node.js 24, npm 11, SDK .NET 10 e SQL Server dedicado para o desenvolvimento da API. Chrome e Windows são requisitos do roteiro de demonstração. Comandos disponíveis a partir da raiz:

```powershell
npm --prefix client ci
dotnet restore server/Xaquiamuni.slnx
dotnet build server/Xaquiamuni.slnx -c Release
npm --prefix client run build -- --configuration production

# Terminais separados para desenvolvimento
dotnet run --project server/src/Api/Xaquiamuni.Api.csproj --launch-profile https
npm --prefix client start
```

O perfil `https` usa `https://localhost:7230`. O Angular serve em `localhost:4200` na configuração padrão da CLI e usa o proxy do repositório. Confiar no certificado HTTPS de desenvolvimento conforme a política da máquina, por exemplo com `dotnet dev-certs https --trust` quando autorizado. Configurar `ConnectionStrings__SqlServer` para uma base dedicada previamente preparada e as chaves de `CpfProtection` por configuração protegida. `EmailConfirmation__PublicFrontendBaseUrl` aponta à origem do frontend quando o e-mail é exercitado. `ResendEmail`, `EmailOutboxWorker`, `ExpiracaoPedidosWorker` e `ProductImages:Storage` são configuração de ambiente. Guardar valores sensíveis em User Secrets ou equivalente. O runtime não prepara automaticamente o esquema.

O [pré-voo](../scripts/Testar-PreVooHomologacao.ps1) confere configuração e alvo esperado. Ele não comprova conectividade, restauração ou deploy. O provisionador em `server/src/Admin` é restrito à instância e base locais autorizadas pelo código.

## Ambiente de demonstração

```powershell
# Modo limpo, padrão
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Iniciar-Demonstracao.ps1

# Modo preenchido, explícito
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Iniciar-Demonstracao.ps1 -ComDadosExemplo
```

O [script](../scripts/Iniciar-Demonstracao.ps1) usa terminal interativo Windows, Chrome, SQL Express local, Node/npm e .NET 10. Compila Angular e .NET em diretórios exclusivos. O host serve HTTPS local com certificado validado pelo pin da sessão, confere health e assets e abre perfis de navegador isolados. Temas, Catálogo IBGE, CEP determinístico, caixa de e-mails em memória e armazenamento descartável permanecem nos dois modos. Os mapas locais de CEP são o padrão; `-ViaCep` seleciona explicitamente o serviço externo, enquanto `-CepSimulado` permanece compatível com a seleção local. Os dois parâmetros não podem ser usados juntos. Workers de envio e expiração ficam desabilitados na demonstração. O menu processa as mensagens locais sob demanda.

| Modo | Dados iniciais e menu |
| --- | --- |
| Limpo | Migrations, um ADMIN sintético e papéis ADMIN e CLIENTE. A validação encontrou **76 tabelas mapeadas vazias**. Retirada disponível pelo comportamento padrão, sem configuração persistida. Sem clientes, categorias, produtos, estoque, PIX, tarifas, contatos ou outras sementes comerciais. |
| Com dados de exemplo | ADMIN e cliente sintéticos, catálogo, imagens, estoque, cadastros de exemplo e configuração fictícia de PIX, retirada, entrega própria e Correios. As opções `3` e `4` copiam as credenciais do cliente. |

Nos dois modos, `1` e `2` copiam as credenciais ADMIN, `5` copia o próximo link de confirmação, `7` copia o de recuperação e `6` limpa a área de transferência. Encerrar com `Q` ou `Ctrl+C`. A base tem GUID, verificação de ausência prévia e descarte por nome exato pertencente à sessão. O host compara inventários por nome antes e depois da limpeza. Sem propriedade comprovada, o recurso fica preservado. Fixtures solicitam explicitamente o modo e os dados necessários. A mudança no padrão do script não altera a massa dos testes. [Implementação](../server/tests/Xaquiamuni.Tests/Integration/DemonstracaoLocal.cs) · [Jornadas](../server/tests/Xaquiamuni.Tests/Integration/SmokeCompraChromeTests.cs)

## Testes e homologação

| Gate aceito | F12.8.12 | F13.2 |
| --- | --- | --- |
| Angular | 765 aprovados | 765 aprovados |
| .NET sem SQL | 974 aprovados | 3 testes focados aprovados |
| SQL amplo | 436 aprovados, zero falhas e ignorados | 2 integrações focadas aprovadas. A suíte ampla não foi repetida |
| Total das três suítes principais | **2.175 aprovados** | Contagens focadas são reportadas separadamente |
| Chrome | 16 jornadas distintas e quatro verificações auxiliares | 3 jornadas e 1 teste de limpeza em falha de inicialização |
| Builds e operação local | Builds aprovados. Cinco avisos Angular conhecidos | Build Angular e .NET Release aprovados. Ambos os modos executados pelo script real e encerrados com `Q` |
| Isolamento SQL | Baseline operacional posterior de 27 bases protegidas. Origem de 12 adicionais inconclusiva | 27 bases preservadas por nome. Recursos das sessões removidos |

Em 2026-12-01, uma consulta somente de leitura ao catalogo da instancia local `.\SQLEXPRESS` encontrou **30 bancos: 4 de sistema e 26 de usuario**. Esse snapshot atual nao reconcilia nominalmente o historico de 27 protegidos e 12 de origem inconclusiva; nao se presume que as contagens representem os mesmos conjuntos. Todos os bancos preexistentes permanecem protegidos. Para gates locais, obter novamente o inventario nominal completo antes/depois e usar somente o banco aleatorio criado pela fixture, apos ela provar ausencia previa; a divergencia historica nao autoriza reutilizar bancos existentes nem impede esse gate quando a verificacao atual for completa e estavel.

A F12.8.12 foi aceita funcionalmente com ressalva operacional. A F12.8.13 permanece adiada. O Chrome verificou modalidades, estoque e caixa, permissões, cotação, rastreamento, PIX, Minha conta, troca de senha e estados representativos de temas e viewports. A F13.2 acrescentou a jornada de configuração inicial, cadastro confirmado e primeiro pedido. Operações administrativas por API no Chrome não equivalem a preencher todos os formulários do painel. Nenhum aceite local homologa os serviços da F14.

```powershell
npm --prefix client test -- --watch=false
dotnet test server/tests/Xaquiamuni.Tests -c Release --filter 'Category!=SqlServerIntegration&FullyQualifiedName!~SmokeCompraChromeTests'

# Integração local opt-in, usando somente bases descartáveis criadas pela fixture
$env:XAQUIAMUNI_RUN_SQLSERVER_INTEGRATION = '1'
dotnet test server/tests/Xaquiamuni.Tests -c Release --filter 'Category=SqlServerIntegration&FullyQualifiedName!~SmokeCompraChromeTests'

# Chrome real após o build Angular, sem executar SQL amplo simultaneamente
$env:XAQUIAMUNI_RUN_CHROME_E2E = '1'
dotnet test server/tests/Xaquiamuni.Tests -c Release --filter 'FullyQualifiedName~SmokeCompraChromeTests.Demonstracao'
```

## Arquitetura aprovada para homologação inicial

**Decisão aprovada para homologação inicial; implementação e validação no Azure pendentes.** Angular e API ASP.NET Core serão publicados no mesmo Azure App Service Linux .NET 10 F1, usando inicialmente o hostname HTTPS padrão. O navegador e `/api` compartilham a mesma origem. Vercel e Static Web Apps não fazem parte da topologia aprovada; recursos já existentes não devem ser removidos. Domínio próprio e plano pago foram adiados. A homologação não representa aceite automático para operação comercial.

```mermaid
flowchart LR
    B["Navegador"] -->|"HTTPS, hostname padrão"| A["Azure App Service Linux F1<br/>Angular SPA + ASP.NET Core .NET 10"]
    A --> S["Azure SQL Database"]
    A --> I["Azure Blob Storage privado"]
    A --> K["Key Vault via Managed Identity"]
    A --> R["Resend"]
```

Os nomes de recursos Azure registrados no planejamento foram informados pelo responsável. Sua existência não valida runtime, isolamento, schema, identidade, RBAC, rede, segredo, integração ou publicação. Nenhum recurso foi consultado nesta revisão. O F1 não oferece deployment slots nem domínio personalizado; staging isolado precisa ser planejado sem presumir slot e sem criar recursos até autorização específica. CPU compartilhada, limites do plano e reinícios podem atrasar workers de expiração, e-mail e limpeza; medir e documentar esses efeitos antes de qualquer aceite comercial.

O build Angular de produção (`client/dist/xaquiamuni/browser`) deve ser incluído no artefato publicável da API e servido como arquivo estático pelo ASP.NET Core. Os códigos-fonte permanecem em `client/` e `server/`. Configurar static files e fallback de SPA de modo que `/` e rotas Angular retornem `index.html`, enquanto `/api` desconhecido continua 404 e `/health`/rotas de health preservam os contratos JSON existentes. `index.html` deve revalidar; conteúdo privado continua `no-store`; assets versionados podem usar cache longo. Não alterar métodos, autenticação, autorização, cookies ou antiforgery das APIs.

A mesma origem preserva o cookie `__Host-` (`Secure`, `HttpOnly`, `SameSite=Lax`) e os tokens antifalsificação sem exigir CORS para o frontend. O fluxo deve ser exercitado contra o host padrão com HTTPS, inclusive login/logout, `Set-Cookie`, mutação protegida, redirecionamentos e cache.

`ProductionWebSecurity` deve continuar aceitando somente `X-Forwarded-For` e `X-Forwarded-Proto` de fontes explicitamente confiáveis. Verificar o peer/rede de entrada no ambiente autorizado antes de configurar a allowlist; não usar curingas, confiar em qualquer proxy ou definir `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. As faixas de proxy publicadas pela plataforma são hipótese sujeita a validação. Não confundir proxies de entrada com IPs de saída que podem ser usados em regras de firewall SQL.

O CI planejado executa build, testes e inspeção do pacote sem deploy automático ou credenciais Azure em PR. Deploy deve ser uma etapa protegida e separada, mediante autorização concreta. SQL, Blob, Key Vault, Data Protection e Managed Identity seguem com privilégio mínimo; imagens e key ring usam armazenamento privado separado. O runtime SQL não recebe papel administrativo nem permissão de alteração de schema permanente. Segredos são inseridos pelo responsável via referências protegidas, nunca no Git, chat ou logs.

Gates SQL locais usam somente banco descartável criado pela fixture e comprovadamente ausente no inventário nominal imediatamente anterior; registrar e comparar inventários completos antes/depois, sem incluir nomes de bancos ou dados pessoais no relatório. A relação histórica 30/27/12 não foi reconstruída por nomes; todos os bancos locais observados ficam protegidos. A decisão de escopo separa `XaquiamuniDB` Azure do SQL local; o banco Azure é exclusivo para homologação e não é alvo de testes automatizados. Gates SQL e Chrome são sequenciais; Chrome só inicia após o gate SQL terminar.

**Exceção controlada de migration Azure:** está formalmente aprovada somente para a inicialização única do schema de `XaquiamuniDB`, destinado exclusivamente à homologação. A execução Azure ainda requer autorização humana explícita para a ação concreta e, imediatamente antes, consulta somente de leitura confirmando zero tabelas de usuário e ausência de `__EFMigrationsHistory`. Antes disso, revisar script idempotente com transação por migration, alinhar `dotnet-ef` à versão `Microsoft.EntityFrameworkCore.Design` usada pelo projeto e testar aplicação e reexecução exclusivamente em banco descartável local criado pela fixture, com inventário nominal antes/depois. Usar identidade de migration separada, temporária e limitada ao `XaquiamuniDB`, com permissões mínimas derivadas do script, removendo-as após o uso. A identidade de runtime conserva apenas permissões de runtime, não recebe DDL e a inicialização da API nunca aplica migrations automaticamente. A exceção não abrange outros bancos, seeds/testes no Azure, migrations futuras ou produção.

**Exceção operacional para o primeiro ADMIN:** está aprovada somente uma criação inicial em `XaquiamuniDB` de homologação, usando o utilitário de console `Xaquiamuni.BootstrapAdmin`; não é um endpoint nem um recurso da API. O utilitário aceita exclusivamente o servidor `xaquiamunidb.database.windows.net`, o banco `XaquiamuniDB`, TLS com certificado verificado e autenticação Entra interativa, sem usuário ou senha SQL. Exige schema/histórico completo, zero ADMIN, ausência de conta conflitante, pré-voo, confirmação textual do banco e autorização humana concreta para cada `--apply`. A operadora informa e confirma e-mail e senha em terminal local protegido; a senha não tem eco e nem e-mail, senha ou identificador da conta são incluídos nas saídas. A operação cria apenas a conta escolhida e seu papel ADMIN em transação serializável com lock, sem alterar contas existentes. Obter e comparar o inventário nominal completo do SQL local imediatamente antes/depois do gate. A exceção não autoriza outros bancos, testes/seeds Azure, alterações de migration, DDL à identidade runtime, bootstrap automático ou uso em produção; a aplicação não cria o primeiro ADMIN.

Na verificação de 2026-12-01, a ferramenta global `dotnet-ef` foi alinhada a **10.0.13**, igual a `Microsoft.EntityFrameworkCore.Design`, `Microsoft.EntityFrameworkCore.SqlServer` e aos demais pacotes EF do projeto. Não atualizar dependências de aplicação para alterar apenas essa ferramenta; ao gerá-la, confirmar novamente `dotnet-ef --version`.


**Script e gate do schema inicial (2026-12-01):** a contagem foi confirmada em 59 migrations e 59 IDs no script, de `20261111054514_InitialIdentitySchema` a `20261130050701_RastrearUploadImagensAzure`. A ferramenta global `dotnet-ef` está em 10.0.13, alinhada ao EF Core do projeto. O script idempotente contém 59 pares `BEGIN TRANSACTION`/`COMMIT`. Para respeitar as regras de batch do SQL Server no script idempotente, o artefato gerado recebeu wrappers `EXEC` em seis criações de trigger e nos dois backfills SQL; os arquivos de migration não foram alterados. Inspeção estática encontrou zero `DROP TABLE`, `DROP COLUMN`, `DELETE FROM` ou `TRUNCATE`; 20 `DROP CONSTRAINT`, 4 `DROP INDEX` e 4 `ALTER COLUMN`. Os dois `UPDATE` de backfill não alteram linhas no alvo vazio.

O teste específico `dotnet test server/tests/Xaquiamuni.Tests/Xaquiamuni.Tests.csproj -c Release --filter 'Category=SqlServerIntegration&FullyQualifiedName~MigrationScriptArtifactSqlServerIntegrationTests' --verbosity minimal` aplicou o script e o executou novamente em um banco vazio criado pela fixture. Resultado final: 1 aprovado, 0 falhas; 59 linhas em `__EFMigrationsHistory`; quantidade de tabelas estável na reexecução. A duração medida do comando foi 6,80 s. O inventário nominal local completo teve 30 bancos antes e depois (4 de sistema e 26 de usuário), nomes idênticos; a fixture limpou somente seu banco descartável. Quatro tentativas anteriores falharam e foram corrigidas antes da aprovação: 23,68 s (parser de teste não reconhecia `GO` com CRLF), 12,68 s (triggers não eram primeira instrução do batch), 6,12 s (backfill `NumeroPublico` no mesmo batch da inclusão da coluna) e 6,14 s (backfill `UtilizadoEmCompra` no mesmo batch da inclusão da coluna). Em todas, os inventários antes/depois permaneceram iguais. Este foi somente o teste do artefato em banco descartável; não foi executada a suíte SQL completa, migration Azure, alteração de permissão ou deploy.

Readiness, `/health/live`, navegação SPA, APIs, proxies, cookies/CSRF, cache, imagens e e-mail devem ser verificados em alvo isolado com dados sintéticos e autorização específica. Preservar os seis temas públicos, modos ADMIN e viewports de 375 px e 1280 px. Para produção, ainda são bloqueadores: schema e procedimento próprios de produção, bootstrap seguro do primeiro ADMIN, configuração/segredos, recuperação, workers, alertas, licença do catálogo IBGE e aceite da responsável.

## Prioridades e histórico

| Prioridade | Pendências |
| --- | --- |
| P0 · homologação inicial | Implementar hospedagem SPA no App Service, artefato unificado e CI sem deploy automático; validar proxies, cookies, antiforgery, cache, HTTPS, Key Vault, Managed Identity, SQL/Blob e isolamento de staging. Só executar gates SQL/Chrome após desbloqueio e sequencialmente. |
| P1 · antes da operação comercial | Schema e política de migrations aprovados, bootstrap ADMIN seguro, remetente Resend, continuidade/alertas dos workers, readiness, restauração ensaiada, dados reais e aceite da responsável. Confirmar licença do IBGE antes da redistribuição pública. Definir procedimento de devolução e exceções comerciais. |
| P2 · após a banca | Cinco avisos Angular, revisão visual humana e acessibilidade. Preservar referência de 27 bases e registrar origem inconclusiva das 12 adicionais sem acessá-las. |
| P3 · evolução | Funcionário/Ajudante, revogação seletiva, estorno financeiro, reversões após conclusão e melhorias avançadas. Rate limiting distribuído passa a requisito se houver escala sem proteção equivalente na borda. |

Os cinco avisos Angular do baseline são bundle inicial de **570,70 kB** para limite de **500 kB** e CSS de `admin-workspace` **4,37 kB**, `store-home` **4,50 kB**, `produto-detalhe` **4,80 kB** e `store-header` **5,78 kB**, com limite de **4 kB** por estilo.

A F13.3 consolida o desenho vigente ao fim da F13.2. As tabelas de decisões, contratos e gates históricos anteriores permanecem consultáveis com `git show dd1ead4:docs/tdd.md`. A decisão arquitetural de publicação foi registrada no planejamento após a F13.3; isso não altera o estado de implementação até F13.2, não conclui gates e não aprova o início de uma etapa de implementação da F14.

## F14.1.6.2 · Autenticação Google

A F14.1.6.1 foi aprovada localmente. A auditoria da F14.1.6.2 aprovou OpenID Connect no backend com Authorization Code e PKCE, preservando a autenticação tradicional e o cookie de sessão do Identity. O Google fica restrito a clientes. Administradores, funcionários e contas com papéis privilegiados ficam fora da integração.

O vínculo identifica o titular pelo provedor e pelo `sub`, mediante autorização explícita do titular da conta local. Coincidências de e-mail e CPF seguem as regras de unicidade e exigem resolução pelo fluxo local. Novas contas mantêm cadastro complementar completo e confirmação local de e-mail. Contas exclusivamente Google são permitidas. A definição futura de senha exige prova Google recente e e-mail local confirmado. A recuperação tradicional exige senha local existente, e a desvinculação exige outro método utilizável.

| Subetapa | Entrega planejada |
| --- | --- |
| F14.1.6.2.1 | Infraestrutura OIDC, configuração por ambiente, callback same-origin, identidade temporária e provedor determinístico exclusivo dos testes. |
| F14.1.6.2.2 | Vinculação de clientes existentes com reautenticação local e prova Google. |
| F14.1.6.2.3 | Cadastro de novos clientes pelo Google com dados completos e confirmação local. |
| F14.1.6.2.4 | Gerenciamento de senha local, recuperação e desvinculação segura. |
| F14.1.6.2.5 | Interface de login, cadastro e métodos de acesso em Minha conta, com acessibilidade e seis temas. |
| F14.1.6.2.6 | Homologação integrada de segurança, rollback e validação manual em ambiente autorizado. |

O middleware usa um ticket externo curto e separado da sessão local no diagnóstico de protocolo. `Authentication:Google` fica desativado por padrão. `LinkingEnabled` e `LinkedLoginEnabled` podem ser ativados independentemente. `RegistrationEnabled` continua reservado para a etapa de cadastro. Qualquer migration exige justificativa e aprovação prévia.

`POST /api/auth/google/link` recebe a senha local em formulário com antifalsificação. O fluxo grava um único marcador pendente por usuário em `AspNetUserTokens`, vinculado pelo state protegido à conta, ao cookie de sessão, ao security stamp e ao prazo de cinco minutos. O callback usa transação serializável e lock transacional SQL para consumir o marcador e gravar `AspNetUserLogins`. Um novo início substitui o marcador anterior. A repetição com o mesmo vínculo é idempotente após nova reautenticação. A substituição do vínculo e a associação de um `sub` pertencente a outra conta são rejeitadas. A identidade de runtime precisa de leitura e escrita nas duas tabelas do Identity e acesso ao lock transacional.

Com `LinkedLoginEnabled` ativo, `POST /api/auth/google/start` inicia login pelo vínculo. O callback usa a conta local resolvida pelo `sub`, revalida seu estado e emite a sessão existente pelo SignInManager. Os dois fluxos de conta concluem diretamente no callback após o consumo do código OIDC.

Com `Authentication:Google:Enabled=true`, fornecer `ClientId`, `ClientSecret` por configuração protegida e `PublicOrigin` com a origem HTTPS canônica. O callback público é `/api/auth/google/callback`. Se o rewrite substituir o cabeçalho Host, configurar o nome DNS exato do backend em `Authentication:Google:UpstreamHost` e incluí-lo em `AllowedHosts` em Production. Manter o redirecionamento do Google na origem pública e conferir que os logs da borda omitem a query do callback na homologação. A desativação de `Enabled` retira as rotas do fluxo na próxima inicialização.
