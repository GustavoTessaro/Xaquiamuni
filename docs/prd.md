# PRD — Xaquiamuni Produtos Naturais

**Versão 0.30 · planejamento de publicação revisado · estado do produto até a F13.2**

O Xaquiamuni é um Trabalho de Conclusão de Curso da Academia do Programador. O MVP tem aceite funcional automatizado em ambiente local isolado. A homologação manual F12.8.13 foi adiada. A publicação e o aceite para vendas reais permanecem pendentes. O desenho técnico e os procedimentos estão no [TDD](tdd.md).

## Sumário

- [Visão e objetivos](#visão-e-objetivos)
- [Perfis de acesso](#perfis-de-acesso)
- [Experiência pública e comercial](#experiência-pública-e-comercial)
- [Atendimento e entrega](#atendimento-e-entrega)
- [Pagamento e ciclo do pedido](#pagamento-e-ciclo-do-pedido)
- [Administração e fabricação](#administração-e-fabricação)
- [Vendas externas e escopo comercial](#vendas-externas-e-escopo-comercial)
- [Requisitos não funcionais e critérios de aceite](#requisitos-não-funcionais-e-critérios-de-aceite)
- [Limitações e planejamento](#limitações-e-planejamento)
- [Rastreabilidade e histórico](#rastreabilidade-e-histórico)

## Visão e objetivos

A Xaquiamuni é uma marca de Vacaria–RS que fabrica sabonetes e velas artesanais desde 2021. A entrevista com a proprietária, com 53 respostas, cinco esclarecimentos complementares e decisões posteriores, identificou a organização da produção como necessidade principal. Catálogo, vendas, materiais e controles eram distribuídos entre o Trienta, anotações e atendimento por canais como WhatsApp. A implantação pretende centralizar esse trabalho. A substituição do Trienta depende de conferência dos dados e saldos iniciais. A possibilidade de exportação ainda precisa ser confirmada.

A proposta de valor é ligar disponibilidade comercial à fabricação. A proprietária pode prever necessidades da receita, reservar materiais, registrar consumo e rendimento, disponibilizar unidades prontas e conciliar vendas e caixa. O público inclui visitantes e clientes da loja, a proprietária administradora, uma pessoa prevista para ajudar na operação e a banca acadêmica. O celular é dispositivo prioritário para a operação.

O site vende somente unidades prontas e disponíveis. Encomendas atendidas fora do site não criam disponibilidade futura no checkout. Economia de tempo, impacto em vendas e benefício operacional real ainda dependem de piloto e medição.

## Perfis de acesso

| Perfil | Estado e acesso |
| --- | --- |
| Visitante | Consulta a vitrine, catálogo, disponibilidade e contato, monta carrinho e pode cadastrar conta ou solicitar recuperação. |
| Cliente | Confirma o e-mail, inicia sessão e acessa exclusivamente o próprio perfil, endereço, pedidos, cotações e comprovantes. |
| Administrador | Opera os módulos administrativos e confirma pagamentos manualmente. A conta é provisionada fora do cadastro público. |
| Funcionário/Ajudante | Parcial. Existe o papel Identity `FUNCIONARIO`. Jornada operacional, gestão de funcionários e permissões por tarefa ainda são planejadas. As operações administrativas vigentes exigem ADMIN. |

## Experiência pública e comercial

- **Vitrine e catálogo.** Categorias dinâmicas, busca, filtros, páginas de produto, variantes, disponibilidade e galeria de fotos. O administrador escolhe a publicação e o tema público. A loja oferece Original, Natal, Black Friday, Páscoa, Ano Novo e Dia das Mães.
- **Produtos e preços.** Cada variante tem identidade, situação, preço e estoque próprios. O cadastro suporta produto simples ou opções, medidas e características com combinações explícitas. Item publicado pode permanecer visível quando esgotado. A vitrine informa disponibilidade sem publicar quantidade de estoque. Os preços e descontos de produto efetivos são determinados pelo servidor. A elegibilidade de promoções de frete considera o subtotal após o desconto de produto.
- **Cadastro e sessão.** O cadastro coleta nome, CPF protegido, e-mail, telefone e endereço. Cliente precisa confirmar o e-mail para entrar. Login e logout atualizam a navegação, inclusive rodapé, e o retorno ao checkout preserva o carrinho no fluxo permitido.
- **Minha conta.** O titular consulta seus dados, edita nome, telefone e endereço padrão e acessa pedidos e cotações. O e-mail de acesso fica somente para leitura. A alteração de senha pode ser solicitada na conta e usa o mesmo fluxo de redefinição por link que a recuperação pública.
- **Endereço e checkout.** O CEP ajuda a preencher o endereço e o servidor valida o destino quando exigido. Campos que o provedor não informa continuam editáveis. Retirada independe do CEP. O checkout apresenta modalidades, descontos e total. Alterações relevantes de preço, frete ou oferta exigem reconfirmação quando o fluxo determina.
- **Histórico e contato.** Pedido tem número público e conserva os dados comerciais confirmados. Pedidos e cotações ficam disponíveis ao titular. A loja publica apenas os contatos comerciais habilitados, com confirmação exigida para WhatsApp. O e-mail comercial é independente da conta administrativa e do remetente de autenticação.

Evidências: [rotas Angular](../client/src/app/app.routes.ts), [checkout](../client/src/app/public-store/checkout.service.ts), [autenticação](../server/src/Api/Autenticacao/AuthEndpoints.cs) e [catálogo](../server/src/Api/Catalogo/CatalogoPublicoEndpoints.cs).

## Atendimento e entrega

| Modalidade | Elegibilidade e atendimento | Reserva e baixa |
| --- | --- | --- |
| Retirada local | Gratuita. ADMIN configura endereço e instruções. O cliente dispensa endereço de entrega. | Reserva na criação do pedido. Preparar e liberar para retirada preservam a reserva. A confirmação da entrega presencial efetua a baixa. |
| Entrega própria | A loja habilita a modalidade, mantém municípios ativos com tarifa e valida o município do endereço. A oferta tem frete e descontos revalidados na compra. Alteração de tarifa, endereço ou elegibilidade pode exigir nova oferta. | Reserva na criação do pedido. A baixa ocorre ao iniciar a entrega própria. Confirmar recebimento encerra a entrega. |
| Correios manual | Disponibilidade condicionada à configuração de cotação postal e à proposta vigente. A loja pesa produtos e embalagem, registra peso e dimensões e consulta preço e prazo manualmente. O cliente consulta, aceita e converte a revisão válida. | Solicitação, publicação e aceitação da proposta não reservam estoque de pedido. A conversão válida cria pedido e reserva. O registro da postagem efetua a baixa. |

Na cotação postal, ADMIN analisa o destino e os itens, obtém preço e prazo no site dos Correios e publica uma proposta com validade. Uma revisão nova preserva as anteriores. Propostas substituídas ou expiradas não podem ser aceitas como vigentes. Alterações de preço de produto podem exigir nova confirmação na conversão. O desconto postal publicado fica congelado na revisão, inclusive se a campanha mudar depois. O pedido preserva o endereço registrado e os valores aceitos.

Após a postagem, o ADMIN registra o código, que pode ser copiado pelo titular para acompanhar a encomenda pelo [portal oficial dos Correios](https://rastreamento.correios.com.br/app/index.php). Consulta de preço, postagem e rastreamento são procedimentos manuais. A aplicação não chama uma API dos Correios.

A proteção da última modalidade operacional preserva retirada ou entrega própria com cidade ativa. A cotação postal manual pode ser habilitada separadamente. No modo limpo, a retirada é o comportamento padrão, sem tarifa municipal nem configuração comercial persistida.

Evidências: [atendimento](../server/src/Api/Catalogo/ConfiguracoesAtendimentoEndpoints.cs), [cotação postal](../server/src/Api/Pedidos/CotacoesCorreiosEndpoints.cs) e [operações do pedido](../server/src/Api/Pedidos/AdminPedidosEndpoints.cs).

## Pagamento e ciclo do pedido

1. O servidor cria o pedido e a reserva somente com estoque elegível, valores aceitos e configuração PIX estruturalmente válida. O bloqueio abrange retirada, entrega própria e conversão postal. Vitrine, carrinho e solicitação ou publicação de cotação permanecem acessíveis sem PIX.
2. A configuração aceita chave aleatória, e-mail, telefone ou CNPJ. ADMIN gerencia a configuração com revisão e recuperação de resultado incerto. O pedido captura as instruções da configuração usada na criação, com valor exato e prazo de **24 horas** a partir da criação. Alterar a configuração não reescreve snapshots existentes. Pedidos legados mantêm a compatibilidade histórica sem preenchimento retroativo fictício.
3. O cliente pode anexar comprovante. A administradora consulta o recebimento e confirma manualmente. Somente a confirmação válida gera a entrada correspondente no financeiro. O comprovante, por si só, não confirma pagamento.
4. Operações repetidas preservam o resultado original quando aceitas como replay. ADMIN pode cancelar com motivo enquanto o pedido aguarda pagamento, antes de vencer e sem confirmação de PIX. Após o prazo, aplica-se a expiração. Ambas encerram as reservas sem baixa física. Confirmação e baixa física são eventos distintos. Pedidos pagos ou concluídos ficam fora desse cancelamento. Devolução bancária e estorno financeiro geral permanecem ausentes.

O PIX é manual. Pagamento por cartão, confirmação automática, integração bancária, QR Code e payload PIX Copia e Cola permanecem fora do escopo entregue.

Evidências: [PIX](../server/src/Api/Pedidos/PagamentoPixManualEndpoints.cs), [comprovantes](../server/src/Api/Pedidos/ComprovantesPixEndpoints.cs) e [criação de pedidos](../server/src/Infraestrutura/Persistencia/EfEstoqueProdutoAcabadoRepository.Pedidos.cs).

## Administração e fabricação

| Área | Capacidade vigente e regra principal |
| --- | --- |
| Dashboard e Agenda | Consultar indicadores de operação, estoques, caixa e compromissos. Agenda administrativa com compromissos por dia e horário opcional. |
| Catálogo | Gerir categorias, preços, produtos, variantes, fotos e vínculos. Fotos de catálogo são publicadas conforme a visibilidade dos produtos. |
| Fornecedores, insumos e compras | Gerir fornecedores e apresentações de compra. Compras suportam linhas simples e kits mistos de insumos. Rascunho de compra não altera estoque. Recebimento integral, conferência e rastreabilidade geram entradas de materiais. Pagamento ao fornecedor é evento financeiro distinto. |
| Receitas e produção | Receitas versionadas por variante. Prévia usa saldo livre e aponta faltas. Ao iniciar a ordem, reserva todos os insumos necessários ou rejeita a operação. Cancelar antes do consumo libera reservas. Concluir registra consumo efetivo dentro da reserva, libera sobras e dá entrada no acabado vendável na mesma transação. Produção parcial permanece futura. |
| Estoque de insumos e acabados | Posições e movimentos com histórico, lotes e condições conforme a política. Cadastro não cria saldo. Vencidos e bloqueados permanecem no físico, fora do utilizável. Saldo livre considera reservas. Contagens, perdas, transferências e compensações aplicam restrições por fluxo. |
| Custos e financeiro | Aquisição preserva quantidade, fator de conversão e custo informado. O financeiro registra PIX confirmado, pagamentos de compras, recebimentos externos e lançamentos manuais. Recebimento físico e consumo de produção não movimentam caixa. Compras de custo desconhecido aparecem como **Valor a conferir**. Valoração, margem e lucro permanecem futuros. |
| Pedidos e cotações | Consultar histórico, confirmar PIX, preparar, liberar, entregar, publicar ou revisar cotação e registrar postagem conforme estado e modalidade. |
| Configurações | Promoções de produto e frete, temas, entregas e fretes, contato comercial e PIX. Alterações posteriores conservam os históricos comerciais já capturados. |
| Auditoria e exclusões | Operações críticas e exclusões protegidas preservam responsabilidade e histórico. Só cadastros elegíveis podem ser excluídos fisicamente. Vínculos impeditivos orientam inativação ou despublicação quando disponíveis. A limpeza durável de imagens respeita referências compartilhadas. |

Unidades comerciais são `UN`, `KIT`, `PAR`, `PCT`, `CX` e `CJ`. Unidades comerciais e medidas descritivas são independentes das unidades de insumo. Insumos usam base g, ml ou unidade, com conversões exatas dentro da dimensão. Formas de compra preservam o fator aplicado na transação. Kits de compra são implementados. Composição de kits de produtos vendidos continua futura.

## Vendas externas e escopo comercial

Vendas externas são **implementadas**. O ADMIN registra manualmente o canal, itens, quantidades e valores de uma venda realizada fora da loja virtual. A criação baixa estoque na mesma transação em que grava a venda. Recebimentos podem ser integrais ou parciais. Somente valores recebidos entram no caixa. Cancelamento exige ausência de recebimento e possibilidade de recompor as posições de origem com segurança.

A venda externa tem registro próprio. Ela não cria pedido do site, cotação, snapshot PIX ou jornada de cliente. Também não sincroniza canais externos automaticamente.

**Decisão comercial pendente.** Uma interpretação do recorte original restringia o registro do sistema a vendas do site. A revisão anterior do PRD já registrava pedidos do site como canal automático e vendas de outros canais como lançamento manual distinto. O código segue esse segundo recorte. A aceitação da implementação não substitui a decisão da responsável sobre operar o módulo em produção, nem sobre substituir completamente o Trienta.

Evidências: [endpoints de vendas externas](../server/src/Api/Estoque/AdminVendasExternasEndpoints.cs) e [integração de vendas externas](../server/tests/Xaquiamuni.Tests/Integration/ReservarProdutoAcabadoSqlServerIntegrationTests.VendasExternas.cs).

## Requisitos não funcionais e critérios de aceite

| Requisito | Cobertura atual e critério de aceite |
| --- | --- |
| Segurança e privacidade | Controles de sessão, autorização por titular, antifalsificação e proteção do CPF implementados. Validar cookies, cache, segredos e origem pública em staging. A evidência não certifica conformidade integral com LGPD. |
| Integridade e concorrência | Operações críticas protegem saldo, histórico e caixa. Exercitar compra concorrente da última unidade, rollback, versão obsoleta, replay e confirmação duplicada sem duplicar efeitos. |
| Rastreabilidade | Preservar variante, valores, endereços e instruções aplicáveis ao pedido. Relacionar entradas, compras, consumo, produção e saídas aos eventos de origem. |
| Responsividade e acessibilidade | Jornada local verificada em combinações de 375 e 1280 px, com temas públicos e ADMIN claro e escuro, e verificações selecionadas de teclado, foco e contraste. A inspeção humana completa permanece pendente. A evidência não certifica conformidade integral com WCAG. |
| Usabilidade | Demonstrar cadastro, checkout e operação do painel sem pré-cadastros de exemplo. A validação da rotina pela proprietária e a medição com clientes continuam pendentes. |
| Disponibilidade e recuperação | Demonstração e testes locais isolados. Continuidade de workers, backup, restauração e monitoramento precisam de validação no destino antes da operação comercial. Metas de disponibilidade e desempenho ainda não foram medidas. |

A F12.8.12 é o aceite funcional automatizado local. A F13.2 validou os dois modos da demonstração, incluindo primeiro cadastro e primeira compra no modo limpo. Os resultados e as limitações do ensaio estão no [TDD](tdd.md#testes-e-homologação).

## Limitações e planejamento

- **Operação e atendimento.** Confirmar abrangência e política de entrega, dados institucionais e zona operacional de validade com a responsável. A tarifa citada na entrevista era uma referência da operação, e a aplicação usa tarifas configuradas por município.
- **Equipe e sessões.** Funcionário/Ajudante e revogação administrativa seletiva de sessões são evolução futura.
- **Financeiro.** Estorno financeiro geral, devoluções bancárias e reversão ampla após conclusão estão ausentes. Definir o procedimento operacional de exceção antes de vender.
- **Escopo futuro.** Pagamentos integrados, automação de frete, encomendas pelo site, integração com canais externos, kits de venda, análises avançadas e migração automatizada do Trienta dependem de aprovação. O escopo atual também não inclui marketplace ou emissão fiscal automática.
- **Publicação.** A arquitetura aprovada para homologação inicial reúne Angular e API ASP.NET Core no Azure App Service Linux .NET 10 F1, sob o hostname HTTPS padrão e mesma origem para `/api`. O build Angular deve ser servido pela API sem unir `client/` e `server/`. Azure SQL, Blob Storage, Key Vault e Managed Identity permanecem no desenho, mas existência reportada não comprova integração configurada ou validada. Implementação, isolamento de staging, configurações, schema e deploy continuam pendentes. Vercel, Static Web Apps e domínio personalizado não fazem parte desta arquitetura; recursos existentes não devem ser removidos e nenhum plano pago está aprovado. Limitações do F1 para slots, domínio e workers devem ser consideradas; homologação inicial não é aceite para operação comercial.
- **Próximos gates.** A F12.8.13 está adiada. A implementação e homologação da arquitetura de publicação dependem de aprovação explícita de cada etapa e dos bloqueios documentados no TDD e na change OpenSpec. Validação comercial e operação real continuam pendentes.

## Rastreabilidade e histórico

| Marco | Entrega consolidada |
| --- | --- |
| F2–F4 | Identidade e e-mails, catálogo e imagens, estoques e movimentos auditáveis. |
| F7–F10 | Pedido e retirada, cadeia de compras e fabricação, vendas externas, financeiro e agenda. |
| F12.8.12 | Homologação integrada local e exigência de PIX válido para novos pedidos. |
| F13.1–F13.2 | Auditoria de prontidão e demonstração limpa por padrão com massa opcional. |
| F13.3 | Consolidação documental do estado vigente. |

| Identificadores históricos | Seção vigente |
| --- | --- |
| RF-01–03 e RF-27–31 | [Perfis](#perfis-de-acesso) e [experiência pública](#experiência-pública-e-comercial) |
| RF-04–14 e RF-25 | [Experiência pública](#experiência-pública-e-comercial) e [administração](#administração-e-fabricação) |
| RF-15–21 | [Atendimento](#atendimento-e-entrega), [pagamento](#pagamento-e-ciclo-do-pedido) e [planejamento](#limitações-e-planejamento) |
| RF-22–24 e RF-26 | [Administração](#administração-e-fabricação), [vendas externas](#vendas-externas-e-escopo-comercial) e [planejamento](#limitações-e-planejamento) |

O detalhamento histórico de requisitos RF/RN, critérios de aceite, decisões da entrevista e versões por fase consta na revisão imediatamente anterior a esta consolidação. Consulte `git show dd1ead4:docs/prd.md` para os identificadores e os resultados históricos, que se referem às etapas registradas.
