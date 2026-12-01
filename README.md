<div align="center">
  <img src="client/public/logo-xaquiamuni.jpeg" alt="Logotipo Xaquiamuni Produtos Naturais" width="220" />

  # Xaquiamuni Produtos Naturais

  **Da matéria-prima à entrega: e-commerce e gestão integrada da produção artesanal.**

  Trabalho de Conclusão de Curso · Academia do Programador

  ![Angular](https://img.shields.io/badge/Angular-22.2.5-DD0031?style=for-the-badge&logo=angular&logoColor=white)
  ![TypeScript](https://img.shields.io/badge/TypeScript-6.0.3-3178C6?style=for-the-badge&logo=typescript&logoColor=white)
  ![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
  ![SQL Server](https://img.shields.io/badge/SQL%20Server-Database-A91D22?style=for-the-badge)
  ![EF Core](https://img.shields.io/badge/EF%20Core-10.0.13-512BD4?style=flat-square)
  ![Tailwind CSS](https://img.shields.io/badge/Tailwind%20CSS-4.3.3-06B6D4?style=flat-square&logo=tailwindcss&logoColor=white)
  ![Testes](https://img.shields.io/badge/Testes%20aprovados-2175-2E7D32?style=flat-square)
  ![Status](https://img.shields.io/badge/Status-Validado%20localmente-B49A55?style=flat-square)

  [Sobre](#-sobre-o-projeto) · [Funcionalidades](#-funcionalidades) · [Arquitetura](#-arquitetura) · [Demonstração](#-demonstração-local) · [Testes](#-testes-e-qualidade) · [Documentação](#-documentação)
</div>

---

## 🌿 Sobre o projeto

A **Xaquiamuni Produtos Naturais** é uma marca de Vacaria (RS) que fabrica sabonetes e velas artesanais desde 2021. O projeto nasceu da necessidade de centralizar atividades antes distribuídas entre ferramentas de gestão, anotações e canais de atendimento.

Desenvolvido como TCC da **Academia do Programador**, o sistema reúne uma loja virtual e um painel administrativo que conecta compras de insumos, fabricação, estoque, vendas e financeiro.

> Mais do que uma vitrine digital, o Xaquiamuni conecta a disponibilidade de cada produto à sua produção e ao estoque real.

As regras de negócio foram desenvolvidas especificamente para a loja, sem utilizar uma plataforma de e-commerce pronta.

## 🎯 Objetivos

- Centralizar o gerenciamento da operação artesanal.
- Planejar a fabricação com base na disponibilidade de insumos.
- Comercializar somente produtos prontos e disponíveis.
- Oferecer uma experiência de compra responsiva e organizada.
- Preservar a rastreabilidade de estoque, pedidos e movimentações financeiras.

## ✨ Funcionalidades

### Loja virtual

| Recurso | Descrição |
| --- | --- |
| Vitrine e catálogo | Categorias, busca, filtros, fotos, variantes e disponibilidade. |
| Conta do cliente | Cadastro, confirmação de e-mail, login, recuperação de senha, perfil e endereço padrão. |
| Carrinho e checkout | Seleção de itens, validação de estoque, descontos e reconfirmação de ofertas alteradas. |
| Entregas | Retirada gratuita, entrega própria por município e cotação manual dos Correios. |
| Pagamento | PIX manual, instruções preservadas no pedido, prazo de 24 horas e comprovante opcional. |
| Acompanhamento | Histórico de pedidos, cotações e código de rastreamento postal. |
| Personalização | Seis temas públicos: Original, Natal, Black Friday, Páscoa, Ano Novo e Dia das Mães. |

### Painel administrativo

| Módulo | Recursos |
| --- | --- |
| Dashboard e agenda | Indicadores operacionais e compromissos. |
| Catálogo | Categorias, produtos, variantes, preços, imagens e publicação. |
| Suprimentos | Fornecedores, insumos, formas de compra, kits e recebimento de materiais. |
| Fabricação | Receitas versionadas, previsão de necessidades, reserva de materiais e ordens de produção. |
| Estoque | Insumos, produtos acabados, lotes, saldos, reservas e movimentações. |
| Pedidos e cotações | Confirmação manual do PIX, preparação, entrega, propostas postais e postagem. |
| Financeiro | Entradas, saídas, contas em aberto, pagamentos de compras e recebimentos. |
| Vendas externas | Registro manual de vendas fora do site, baixa de estoque e recebimentos próprios. |
| Configurações | Promoções de produtos e fretes, modalidades de entrega, contato, PIX e temas. |
| Auditoria | Histórico de operações críticas e exclusões condicionadas à integridade dos dados. |

O painel dispõe de modos claro e escuro. O uso comercial do módulo de vendas externas ainda depende do aceite da proprietária.

### Perfis de acesso

| Perfil | Acesso |
| --- | --- |
| Visitante | Vitrine, catálogo, carrinho e cadastro. |
| Cliente | Compra e acompanhamento dos próprios dados, pedidos e cotações. |
| Administrador | Gestão da operação e confirmação de pagamentos. |
| Funcionário/Ajudante | Papel Identity existente; jornada e permissões específicas ainda não implementadas. |

## 🏭 Da produção à venda

```mermaid
flowchart TD
    A[Fornecedores] --> B[Compra e recebimento de insumos]
    B --> C[Estoque de matérias-primas]
    C --> D[Receitas e ordens de produção]
    D --> E[Reserva e consumo de materiais]
    E --> F[Estoque de produtos acabados]
    F --> G[Catálogo e checkout]
    G --> H[Pedido e reserva de estoque]
    H --> I[Confirmação manual do PIX]
    I --> J[Preparação e atendimento]
    I --> K[Entrada financeira]
    J --> L[Baixa física conforme modalidade]
```

A conclusão da produção registra o consumo efetivo, libera sobras reservadas e disponibiliza o produto acabado na mesma transação. A confirmação do pagamento e a baixa física do estoque são eventos distintos.

| Modalidade | Reserva | Baixa física |
| --- | --- | --- |
| Retirada | Criação do pedido | Entrega presencial |
| Entrega própria | Criação do pedido | Início da entrega |
| Correios | Conversão da cotação em pedido | Registro da postagem |

A solicitação de cotação postal não reserva estoque. Pedidos novos exigem configuração PIX válida; cancelamentos permitidos e expiração liberam reservas sem baixa física.

## 📸 Galeria do sistema

<!-- Para adicionar capturas, salve os arquivos em docs/screenshots/ e substitua o texto de cada seção por imagens Markdown com caminhos relativos. Exemplo: ![Vitrine](docs/screenshots/vitrine.png) -->

<details>
<summary><strong>🛍️ Loja virtual e catálogo</strong></summary>

Capturas a adicionar: vitrine, página de produto e temas públicos.

</details>

<details>
<summary><strong>🛒 Carrinho, checkout e pagamento</strong></summary>

Capturas a adicionar: carrinho, modalidades de entrega, cotação e instruções PIX.

</details>

<details>
<summary><strong>👤 Minha conta e acompanhamento</strong></summary>

Capturas a adicionar: perfil, pedidos, cotações e rastreamento.

</details>

<details>
<summary><strong>📊 Painel administrativo</strong></summary>

Capturas a adicionar: dashboard, catálogo e configurações.

</details>

<details>
<summary><strong>🏭 Produção, estoque e financeiro</strong></summary>

Capturas a adicionar: compras, receitas, ordens de produção, estoques e financeiro.

</details>

## 🏗️ Arquitetura

A aplicação utiliza uma SPA Angular e uma API REST em ASP.NET Core, com separação entre domínio, aplicação e infraestrutura.

```mermaid
flowchart LR
    UI[Angular SPA] -->|HTTP / JSON| API[ASP.NET Core Minimal APIs]
    API --> APP[Aplicação]
    API --> INF[Infraestrutura]
    APP --> DOM[Domínio]
    INF --> APP
    INF --> DOM
    INF --> DB[(SQL Server)]
    INF --> IMG[Armazenamento local de imagens]
    INF --> CEP[ViaCEP]
    INF --> MAIL[Resend / Outbox]
```

| Camada | Responsabilidade |
| --- | --- |
| Domínio | Entidades e invariantes de negócio. |
| Aplicação | Casos de uso, contratos e orquestração. |
| Infraestrutura | EF Core, Identity, repositórios, arquivos, integrações e workers. |
| API | Contratos HTTP, autenticação, autorização e composição de dependências. |
| Angular | Vitrine, painel administrativo, navegação e interação com a API. |

## 🛠️ Tecnologias

| Frontend | Backend | Qualidade e ferramentas |
| --- | --- | --- |
| Angular 22.2.5 | C# / .NET 10 | Vitest 5.1.0 |
| TypeScript 6.0.3 | ASP.NET Core Minimal APIs | xUnit 2.9.3 |
| RxJS 7.8.2 | EF Core 10.0.13 | Chrome E2E |
| Tailwind CSS 4.3.3 | ASP.NET Core Identity | Git / PowerShell |
| Angular CLI 22.2.6 | SQL Server / SkiaSharp 4.156.1 | Node.js 24 / npm 11 |

## 📁 Estrutura do repositório

```text
Xaquiamuni/
├── client/                    # Aplicação Angular
│   ├── public/                # Logo, favicon e temas
│   └── src/app/
│       ├── admin/             # Painel administrativo
│       ├── public-store/      # Loja virtual
│       ├── core/              # Serviços e infraestrutura frontend
│       └── shared/            # Recursos compartilhados
├── server/
│   ├── Xaquiamuni.slnx
│   ├── src/
│   │   ├── Dominio/
│   │   ├── Aplicacao/
│   │   ├── Infraestrutura/
│   │   ├── Api/
│   │   └── Admin/             # Provisionador local de terminal
│   ├── tests/                 # Testes automatizados
│   └── tools/                 # Pré-voo e demonstração
├── scripts/                   # Automação local
├── docs/
│   ├── prd.md
│   └── tdd.md
└── README.md
```

## 🚀 Instalação e execução

### Pré-requisitos

- Git, Node.js 24 e npm 11.
- SDK .NET 10.
- SQL Server com banco dedicado ao desenvolvimento.
- Windows, Chrome e SQL Server Express local (`.\SQLEXPRESS`) para a demonstração.

### Preparação

```powershell
git clone https://github.com/GustavoTessaro/Xaquiamuni.git
cd Xaquiamuni
npm --prefix client ci
dotnet restore server/Xaquiamuni.slnx
```

### Execução em desenvolvimento

Antes de iniciar, configure uma base dedicada com esquema preparado e as chaves de proteção de CPF. O runtime não aplica migrations automaticamente. Consulte o [TDD](docs/tdd.md#ambiente-de-desenvolvimento) para configuração protegida e provisionamento local.

```powershell
# Terminal 1 — API
dotnet run --project server/src/Api/Xaquiamuni.Api.csproj --launch-profile https
```

```powershell
# Terminal 2 — Frontend
npm --prefix client start
```

| Serviço | Endereço local |
| --- | --- |
| Angular | http://localhost:4200 |
| API | https://localhost:7230 |
| Health check | https://localhost:7230/health |

O proxy Angular encaminha `/api` para o backend. O health check atual indica processo ativo, não disponibilidade do SQL. Use `dotnet dev-certs https --trust` somente se necessário e autorizado.

### Configuração protegida

| Configuração | Finalidade |
| --- | --- |
| `ConnectionStrings__SqlServer` | Conexão ao banco dedicado. |
| `CpfProtection` | Chaves de proteção de CPF. |
| `EmailConfirmation__PublicFrontendBaseUrl` | Origem pública dos links de autenticação. |
| `ResendEmail` / `EmailOutboxWorker` | Envio e processamento de e-mails. |
| `ExpiracaoPedidosWorker` | Processamento de pedidos vencidos. |
| `ProductImages:Storage` | Armazenamento de imagens. |

Utilize User Secrets ou configuração protegida equivalente. Nunca versione credenciais ou chaves reais.

## 🖥️ Demonstração local

> [!TIP]
> Para conhecer o sistema sem configurar uma loja real, utilize o ambiente de demonstração isolado.

### Modo limpo — padrão

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Iniciar-Demonstracao.ps1
```

Inicia com um ADMIN sintético e registros técnicos essenciais, sem clientes, produtos, categorias, estoque ou PIX pré-cadastrados. Ideal para apresentar a implantação inicial.

### Modo com dados de exemplo

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Iniciar-Demonstracao.ps1 -ComDadosExemplo
```

Inclui contas sintéticas, catálogo, imagens, estoque e configurações fictícias de atendimento e PIX para experimentar uma compra.

<details>
<summary><strong>Menu interativo e isolamento</strong></summary>

| Tecla | Ação |
| --- | --- |
| `1` / `2` | Copiar credenciais ADMIN. |
| `3` / `4` | Copiar credenciais do cliente (modo preenchido). |
| `5` | Copiar próximo link local de confirmação. |
| `7` | Copiar próximo link local de recuperação. |
| `6` | Limpar clipboard. |
| `Q` | Encerrar a demonstração. |

O script compila os componentes, cria banco e diretórios exclusivos, utiliza HTTPS local, CEP simulado e e-mails em memória. Workers de envio e expiração ficam desabilitados. Não são realizados pagamentos ou envios reais. Encerre normalmente com `Q` para permitir a limpeza dos recursos pertencentes à sessão.

</details>

## 🔐 Segurança e integridade

- Autenticação ASP.NET Core Identity com cookies seguros e autorização por perfil e titularidade.
- Proteção CSRF, rate limiting e validação de redirecionamentos.
- CPF cifrado com AES-GCM e fingerprint HMAC para pesquisa.
- Confirmação de e-mail e redefinição de senha por tokens com validade limitada.
- Transações SQL, controle de concorrência, revisões e idempotência em operações críticas.
- Snapshots de preços, descontos, endereços e instruções PIX.
- Validação de uploads, comprovantes privados e limpeza durável de imagens.
- Preservação de histórico e prevenção de duplicidade de baixas e lançamentos financeiros.

Esses controles foram verificados localmente; não constituem certificação de conformidade com LGPD ou WCAG nem homologação de segurança em produção.

## 🔌 Integrações externas

| Serviço | Uso |
| --- | --- |
| [ViaCEP](https://viacep.com.br/) | Consulta de CEP pelo backend. |
| [IBGE](https://servicodados.ibge.gov.br/api/docs/localidades?versao=1) | Catálogo embarcado de 5.571 localidades em 27 UFs; licença específica de redistribuição ainda inconclusiva. |
| [Resend](https://resend.com/) | E-mails transacionais por outbox. |
| [Correios](https://www.correios.com.br/) | Consulta manual de preço, prazo e rastreamento; sem integração automática por API. |
| PIX | Pagamento e conferência manual, sem integração bancária. |

## 🧪 Testes e qualidade

### Homologação integrada — F12.8.12

| Suíte | Aprovados |
| --- | ---: |
| Angular | 765 |
| .NET sem SQL | 974 |
| Integrações SQL Server | 436 |
| **Total** | **2.175** |

Além dessas suítes, foram aprovadas 16 jornadas Chrome distintas e quatro verificações auxiliares. Na F13.2, os dois modos de demonstração foram executados pelo script real, com testes focados adicionais e preservação das 27 bases protegidas. A suíte SQL ampla não foi repetida nessa etapa.

<details>
<summary><strong>Executar testes e builds</strong></summary>

```powershell
npm --prefix client test -- --watch=false
dotnet test server/tests/Xaquiamuni.Tests -c Release --filter 'Category!=SqlServerIntegration&FullyQualifiedName!~SmokeCompraChromeTests'

npm --prefix client run build -- --configuration production
dotnet build server/Xaquiamuni.slnx -c Release
```

Integrações SQL opt-in, em ambiente local autorizado com bases descartáveis exclusivas:

```powershell
$env:XAQUIAMUNI_RUN_SQLSERVER_INTEGRATION = '1'
dotnet test server/tests/Xaquiamuni.Tests -c Release --filter 'Category=SqlServerIntegration&FullyQualifiedName!~SmokeCompraChromeTests'
```

Chrome real, após o build Angular e sem executar a regressão SQL ampla simultaneamente:

```powershell
$env:XAQUIAMUNI_RUN_CHROME_E2E = '1'
dotnet test server/tests/Xaquiamuni.Tests -c Release --filter 'FullyQualifiedName~SmokeCompraChromeTests.Demonstracao'
```

</details>

O aceite automatizado é local. A homologação manual foi adiada. Permanecem cinco avisos de orçamento Angular e uma ressalva histórica de isolamento SQL, detalhada no TDD.

## ☁️ Publicação e infraestrutura

**Arquitetura aprovada para homologação inicial; implementação e publicação ainda não validadas.**

```mermaid
flowchart LR
    U[Navegador] -->|HTTPS, hostname padrão| A[Azure App Service Linux F1<br/>Angular + ASP.NET Core .NET 10]
    A --> S[(Azure SQL Database)]
    A --> B[Azure Blob Storage]
    A --> K[Key Vault via Managed Identity]
    A --> R[Resend]
```

O build Angular de produção será servido pelo ASP.NET Core no mesmo hostname HTTPS; as chamadas do frontend continuam relativas a `/api`, preservando cookies e antiforgery sem CORS entre frontend e API. Os fontes `client/` e `server/` permanecem separados. A existência de recursos Azure informada pelo responsável não comprova integração, configuração, isolamento ou publicação validados.

Esta topologia não usa Vercel nem Static Web Apps, e não autoriza excluir recursos existentes. O hostname padrão será usado inicialmente. Domínio personalizado e planos pagos foram adiados. O App Service F1 não oferece deployment slots nem domínio personalizado; o plano de staging isolado não pode presumir slots nem criar recursos sem autorização específica. Limites do F1 e possíveis atrasos de workers precisam ser avaliados. Homologação inicial não é aceite para operação comercial.

A publicação unificada, CI, segurança de forwarded headers, SQL, Blob, Key Vault, Managed Identity, secrets, schema e bootstrap seguro do primeiro ADMIN ainda precisam ser implementados ou validados conforme as tarefas da change OpenSpec [`preparar-publicacao-p0`](openspec/changes/preparar-publicacao-p0/tasks.md). Os gates SQL e Chrome não são considerados aprovados; não execute migrations nem use bases compartilhadas. O estado atual e os bloqueios estão detalhados no [TDD](docs/tdd.md#arquitetura-aprovada-para-homologação-inicial).

## 🤖 Agentes de desenvolvimento

O GitHub Copilot é o agente principal; Codex é a alternativa e OpenCode uma opção adicional. Todos devem seguir [`AGENTS.md`](AGENTS.md), com o PRD e o TDD como referências principais. As skills compartilhadas do OpenSpec ficam em `.agents/skills/` e atendem aos três agentes.

O OpenSpec foi inicializado para GitHub Copilot, Codex e OpenCode, conforme os identificadores registrados em `.agents/skills/.openspec-target`. A integração de arquivos está preparada para os três; a execução nativa de Copilot e Codex não pôde ser validada neste ambiente: a extensão GitHub Copilot e o executável `codex` não foram encontrados no VS Code/PATH.

Abra o OpenCode na raiz do repositório com `opencode`. Para consultar a etapa e seus bloqueios sem executar alterações, use `/estado-fase`. Os fluxos OpenSpec estão disponíveis como `/openspec-propose` no Copilot e OpenCode, e `$openspec-propose` no Codex. Só inicie uma etapa após aprovação humana explícita; não inicie a F14.1.6.2.3 nem a F14.1.7.

No terminal, `openspec list` mostra mudanças ativas, `openspec list --specs` lista as especificações existentes e `openspec validate --all --no-interactive` valida os artefatos. O catálogo oficial do OpenCode lista `opencode/deepseek-v4.1-flash-free` como **DeepSeek V4.1 Flash Free**, com custo de entrada e saída igual a zero; esse identificador está definido como modelo padrão do projeto. A autenticação foi concluída manualmente sem créditos ou dados de pagamento, conforme informado pelo usuário. Em 01/12/2026, o usuário também confirmou uma análise somente de leitura do Xaquiamuni com DeepSeek V4.1 Flash Free no modo Plan, variante High. O resultado foi relatado como bem-sucedido; esta sessão não repetiu a chamada.

**Pendências documentais da trilha Google (verificação em 01/12/2026):** o cabeçalho de `docs/tdd.md` ainda declara implementação até F13.2, embora o documento e o commit atual incluam detalhes de vinculação/login Google. Não foi localizado no TDD, README ou histórico consultado um resultado registrado dos gates específicos de F14.1.6.2.1 e F14.1.6.2.2, nem um registro explícito de aprovação humana da F14.1.6.2.2. Isso não prova que os gates ou a aprovação não ocorreram; seus resultados permanecem sem evidência documental consultável e não devem ser presumidos. Não atualizar o status dessas etapas nem iniciar F14.1.6.2.3 sem confirmação e aprovação humanas.

## 📚 Documentação

| Documento | Conteúdo |
| --- | --- |
| [PRD — Product Requirements Document](docs/prd.md) | Visão, requisitos, regras comerciais e critérios de aceite. |
| [TDD — Technical Design Document](docs/tdd.md) | Arquitetura, contratos, banco, segurança, testes e operação. |

## 🔭 Limitações e evolução

- Homologação manual e aceite comercial pendentes.
- Publicação e validação em staging ainda não realizadas.
- Funcionário/Ajudante sem jornada operacional própria.
- Estorno financeiro geral e devoluções bancárias não implementados.
- Pagamentos integrados, automação postal e encomendas pelo site fora do escopo entregue.
- Migração do Trienta, uso comercial de vendas externas e condições de redistribuição do catálogo IBGE ainda precisam de confirmação.

---

## 👨‍💻 Autoria

Desenvolvido por **[Gustavo Tessaro](https://github.com/GustavoTessaro)** como Trabalho de Conclusão de Curso da **Academia do Programador**, a partir das necessidades reais da Xaquiamuni Produtos Naturais.

<div align="center">

## ⭐ Se este projeto foi útil para você, considere deixar uma estrela no repositório!

</div>

<div align="center">
  <img src="client/public/logo-xaquiamuni.jpeg" alt="Xaquiamuni" width="85" />

  **Tecnologia a serviço do cuidado artesanal.**

  [Repositório do projeto](https://github.com/GustavoTessaro/Xaquiamuni)
</div>
