# Spec Delta

## Purpose

Permite provisionar de forma controlada a primeira conta ADMIN de uma homologação sem conceder esse poder ao cadastro público ou à API de runtime.

## ADDED Requirements

### Requirement: Bootstrap ADMIN somente por ferramenta de operador
O sistema MUST permitir a atribuição inicial de ADMIN somente por uma ferramenta de console executada pelo operador, sem rota HTTP pública ou caminho de cadastro que conceda esse papel.

#### Scenario: Cadastro público não concede ADMIN
- **WHEN** uma pessoa cria uma conta pelos fluxos públicos
- **THEN** a conta não recebe o papel ADMIN

#### Scenario: Bootstrap pela API
- **WHEN** uma requisição HTTP tenta criar ou promover a primeira conta ADMIN
- **THEN** a API não oferece uma operação de bootstrap e não altera papéis

### Requirement: Bootstrap restrito ao alvo e schema aprovados
A ferramenta MUST recusar qualquer destino diferente do servidor e banco explicitamente autorizados, bem como schema ausente, incompleto ou incompatível, sem executar migrations.

#### Scenario: Pré-voo sem escrita
- **WHEN** o operador executa o pré-voo no alvo aprovado com o histórico e schema completos
- **THEN** a ferramenta informa somente o estado necessário para decidir e não altera dados

#### Scenario: Destino ou schema inválido
- **WHEN** o destino diverge do alvo aprovado ou as migrations/schema não correspondem à aplicação
- **THEN** a ferramenta recusa a operação sem escrever dados nem aplicar migrations

### Requirement: Criar somente o primeiro ADMIN sem alterar contas existentes
A ferramenta MUST criar a conta e atribuir ADMIN atomicamente somente quando não houver administrador nem conta conflitante, e MUST recusar estados que possam alterar outro usuário ou criar um segundo administrador.

#### Scenario: Primeiro ADMIN elegível
- **WHEN** o operador confirma o alvo, informa uma conta elegível e não existe ADMIN
- **THEN** a ferramenta cria essa conta e seu papel ADMIN em uma única transação

#### Scenario: Conta ou administrador conflitante
- **WHEN** já existe outro ADMIN, a conta indicada já existe sem ser o bootstrap esperado, ou o estado é inconsistente
- **THEN** a ferramenta não altera contas ou papéis existentes e informa a recusa sem dados pessoais

#### Scenario: Execuções concorrentes
- **WHEN** dois processos tentam executar o bootstrap simultaneamente
- **THEN** no máximo uma criação é confirmada e a outra execução observa o resultado ou recusa sem duplicar o administrador

### Requirement: Credenciais do bootstrap não são expostas
A ferramenta MUST solicitar a senha sem eco no terminal e MUST omitir senha e e-mail de logs e saídas de diagnóstico.

#### Scenario: Entrada protegida e saída sanitizada
- **WHEN** o operador executa o modo de aplicação e informa os dados da conta
- **THEN** a senha não aparece na tela ou saída da ferramenta e o e-mail não é registrado em logs
