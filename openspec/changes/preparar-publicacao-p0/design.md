# Desenho

## Contexto

Ver [proposta](./proposal.md) para motivação. O destino no TDD é Angular no Vercel, com `/api` encaminhado pela mesma origem para a API .NET no Azure App Service, Azure SQL, imagens em Blob e envio via Resend.

O responsável informa que foram criados `Grupo_Recurso_XAQUIAMUNI`, `AppWebXaquiamuni`, `XaquiamuniService`, `xaquiamunidb`, `XaquiamuniDB` e `xaquiamunistorage`. Trato isso como informação fornecida, não como validação independente. A lista não informa se cada recurso é staging ou produção nem demonstra stack, schema, identidade, rede, roles, containers ou deploy.

O repositório não contém `vercel.json`, workflow `.github/workflows` ou script de deploy identificado. Há builds Angular e .NET e um pré-voo local. O pré-voo não prova conexão, restauração ou deploy.

O startup em Production valida SQL remoto com criptografia, chaves de CPF, origem HTTPS, Resend e workers. Também exige `AllowedHosts`, proxy confiável e Data Protection persistente em Blob, com chave protegida por Key Vault. `ProductionWebSecurity` exige `DataProtection:KeyVaultKeyUri`; a lista de recursos não cita Key Vault. O armazenamento de imagens usa identidade gerenciada, e seu container deve ser distinto do container/objeto do key ring. Readiness verifica SQL e imagens; `/health/live` verifica somente processo. O TDD informa que o provisionador ADMIN atual é local e que bootstrap seguro em Azure está pendente.

## Objetivos / Não objetivos

**Objetivos:**

- Fazer um caminho executável do baseline local ao staging e depois à publicação técnica, marcando responsável manual e tarefa local do Copilot.
- Distinguir os recursos informados dos requisitos de configuração ainda não comprovados e dos ambientes que precisam ser criados ou designados.
- Manter bloqueados gates SQL/migrations até reconciliação de inventário e resolução da regra de `AGENTS.md`.
- Reservar aceite comercial para depois dos requisitos P0/P1 e sem tratar os gates Google como aprovados.

**Não objetivos:**

- Consultar, autenticar, provisionar ou modificar recursos reais nesta revisão.
- Acessar SQL, aplicar migrations, criar seeds ou testar contra bancos compartilhados, staging ou produção.
- Implementar agora configuração Vercel, bootstrap de ADMIN ou qualquer outra mudança de código.
- Iniciar F14.1.6.2.3 ou F14.1.7.

## Decisões

1. **Identificar primeiro o ambiente de cada recurso.** O staging deve ser isolado de dados de produção. Se os recursos reportados forem de produção, criar ou designar slot e recursos de teste separados antes de validar integração. Não inferir o papel pelo nome.

2. **Preservar a arquitetura same-origin do TDD.** O navegador chama `/api` na origem do Vercel, que encaminha ao App Service. `api.xaquiamuni.com.br` só será configurado como hostname do upstream se o responsável confirmar que é necessário; os valores DNS e de proxy vêm dos provedores, não serão inventados.

3. **Exigir identidade gerenciada e dependências duráveis.** Confirmar ou criar Key Vault e chave; configurar containers privados separados para imagens e Data Protection; conceder somente as operações mínimas à identidade do App Service. Alternativa de chaves no filesystem local é rejeitada por incompatibilidade com reinício/escala e com o desenho de produção existente.

4. **Separar configuração de execução de segredos.** O Copilot pode preparar nomes de settings e validar configuração sintética. O responsável insere valores e referências secretas no portal/Key Vault; nenhum valor real deve aparecer em chat, arquivo, comando ou log.

5. **Não contornar a restrição SQL.** A divergência já registrada (30 versus 27 + 12) precisa ser resolvida pelo responsável antes de gate SQL. Testes de integração usam fixture e banco descartável novo, com inventário nominal antes/depois. Há incompatibilidade explícita entre o ensaio de migrations no staging previsto pelo TDD e a proibição de migrations em homologação/produção em `AGENTS.md`; sem decisão formal aprovada, não testar nem migrar esses ambientes.

6. **Tratar bootstrap do primeiro ADMIN como dependência própria.** Não usar o provisionador local contra Azure SQL. Se não existir procedimento operacional aprovado, uma mudança separada deve definir e testar a criação segura, sem endpoint público privilegiado.

7. **Separar publicação técnica de venda real.** Preview/staging pode anteceder o aceite comercial, mas ativar vendas exige P0/P1, incluindo schema compatível por procedimento autorizado, ADMIN seguro, Resend, workers, recuperação e aceite responsável. A licença de redistribuição do catálogo IBGE precisa de confirmação antes de expor o catálogo publicamente.

8. **Manter autenticação Google desligada na publicação.** F14.1.6.2.3 permanece em espera e os gates/aceites anteriores não foram comprovados; o recurso não é requisito do PRD para publicar. Alternativa de ativá-lo por já haver código foi rejeitada até evidência e aprovação específicas.

## Riscos / Trade-offs

- **Um recurso existente pode ser produção, não staging.** → Não apontar testes, migrations ou seeds a ele; exigir designação e alvo descartável isolado.
- **Key Vault não estar criado/configurado.** → Bloquear startup em Production até fornecer URI/chave e RBAC corretos; não substituir por proteção menos segura.
- **Ausência de procedimento de primeiro ADMIN.** → Bloquear operação comercial; definir mecanismo em change separada e aprovada.
- **A política atual impede migrations em staging/produção.** → Resolver formalmente antes da aplicação de schema; se não houver decisão, deixar publicação funcional bloqueada.
- **Vercel/Registro.br/Resend ainda não confirmados.** → Usar preview e host temporário para staging; só promover DNS após receber registros oficiais e validar TLS.
- **Pendências P2/P3 podem ser confundidas com bloqueios.** → Avisos Angular e descompasso da ferramenta EF podem ser adiados se builds/gates relevantes passarem; itens P1 não são dispensados para venda real.

## Plano de migração

1. O Copilot executa baseline local sequencial e prepara os artefatos, sem SQL/Chrome simultâneos.
2. O responsável designa staging, configura identidade, Key Vault, containers, SQL e settings pelo portal sem compartilhar segredos.
3. Copilot prepara o rewrite Vercel e valida builds localmente; o responsável cria projeto/preview e configura DNS/Resend quando necessário.
4. Executar primeiro o gate SQL exclusivamente em fixture descartável com inventários antes/depois; somente depois executar Chrome. O gate Chrome existente usa a demonstração local, não uma base compartilhada de staging.
5. Publicar para staging isolado e validar readiness, proxy, cookies/CSRF, cache, TLS, imagens e e-mail usando somente dados sintéticos e alvos descartáveis autorizados.
6. Não promover a produção até resolver bootstrap ADMIN, schema/migrations, autorização de deploy e aceite P0/P1. A promoção final é ação manual autorizada; nenhuma etapa deste plano executa recursos por padrão.

## Questões em aberto

- Os recursos informados são staging ou produção? Existe slot e banco isolado para staging?
- Há Key Vault criado fora da lista fornecida? Qual identidade gerenciada será usada?
- O domínio `xaquiamuni.com.br` está registrado e a configuração de `api.xaquiamuni.com.br` é necessária ao proxy?
- Qual procedimento aprovado permite estabelecer schema em um ambiente real sem violar `AGENTS.md`?
- Qual change ou runbook autorizará o bootstrap inicial do ADMIN em Azure?
