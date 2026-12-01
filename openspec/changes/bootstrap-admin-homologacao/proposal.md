# Proposal

## Why

A demonstração da homologação precisa de uma conta ADMIN, e o PRD determina que essa conta seja provisionada fora do cadastro público. O utilitário de console existente já valida schema e destino, mas a política vigente ainda não autoriza seu uso único no `XaquiamuniDB` Azure.

Esta mudança pertence à prioridade P0 de homologação inicial; não inicia nem antecipa F14.1.6.2.3 ou F14.1.7.

## What Changes

- Restringir e validar o fluxo existente de console para um único bootstrap explícito no servidor e banco de homologação aprovados.
- Exigir pré-voo do schema completo, histórico de migrations compatível, ausência de ADMIN e ausência de conta conflitante; confirmar o alvo antes da escrita.
- Criar somente a conta ADMIN escolhida pelo operador, em uma transação serializável com proteção contra concorrência; solicitar senha em terminal sem eco e não registrar senha nem e-mail.
- Manter o fluxo fora da API pública, sem credenciais fixas, migrations automáticas, grants novos à identidade runtime ou seeds de demonstração.
- Formalizar uma exceção operacional estreita para esse bootstrap, separada da exceção de migration, com autorização concreta e inventário nominal antes/depois.
- Testar somente com a fixture SQL descartável; preservar os demais bancos existentes.

## Capabilities

### New Capabilities

- `admin-bootstrap`: provisionamento operador-controlado e não público da primeira conta ADMIN da homologação.

### Modified Capabilities

Nenhuma.

## Impact

- Código existente a avaliar: `server/tools/Xaquiamuni.BootstrapAdmin`, `server/src/Admin` e seus testes.
- Documentação normativa: atualização mínima de `AGENTS.md` e `docs/tdd.md` para a exceção limitada; PRD permanece a referência do papel ADMIN.
- Dados: uma conta e sua atribuição de papel no `XaquiamuniDB`, somente após revisão da change e autorização concreta da execução. Nenhuma tabela de negócio, migration ou outro banco será alterado.
- Sem endpoint, dependência de aplicação ou configuração de credenciais em código.
