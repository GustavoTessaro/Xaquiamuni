import { FormatoInputDirective } from '../../shared/formato-input.directive';
import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectorRef,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  inject,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Observable, forkJoin } from 'rxjs';
import { AdminAuthService } from '../../core/admin-auth/admin-auth.service';
import { OperacaoPendenteStore } from '../../core/admin-estoque/operacao-pendente.store';
import {
  ComprasMateriasPrimasService,
  ResumoCompra,
} from '../../core/compras-materias-primas.service';
import {
  ComandoFinanceiro,
  ContaEmAberto,
  CompraFinanceira,
  FinanceiroService,
  LancamentoFinanceiro,
  MeioFinanceiro,
  PagamentoFornecedor,
  TentativaFinanceira,
  meiosFinanceiros,
} from '../../core/financeiro.service';
import { AdminWorkspaceComponent } from '../admin-workspace.component';
import { AdminMovimentacoesFinanceirasComponent } from './admin-movimentacoes-financeiras.component';
import { AdminContasEmAbertoComponent } from './admin-contas-em-aberto.component';
import { AdminDevolucoesPendentesComponent } from './admin-devolucoes-pendentes.component';
import { AdminVisaoFinanceiraComponent } from './admin-visao-financeira.component';
import { decimalEscalado, decimalTexto, exibirReais } from '../compras/compra-decimais';
import { dataCivilValida } from '../compras/recebimento-pendente';

const uuid = /^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i;
function hoje(): string {
  const data = new Date();
  return [data.getFullYear(), data.getMonth() + 1, data.getDate()]
    .map((n) => String(n).padStart(2, '0'))
    .join('-');
}

export function centavosFinanceiros(entrada: string): bigint | null {
  const texto = entrada.trim();
  if (!/^(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d{1,2})?$/.test(texto)) return null;
  const valor = decimalEscalado(texto.replaceAll('.', ''), 2, 17);
  return valor !== null && valor > 0n && valor <= 9223372036854775807n ? valor : null;
}

function tentativaIntegra(tentativa: TentativaFinanceira): boolean {
  if (
    !tentativa ||
    !uuid.test(tentativa.chave) ||
    !tentativa.corpo ||
    typeof tentativa.corpo !== 'object' ||
    Array.isArray(tentativa.corpo)
  )
    return false;
  const corpo = tentativa.corpo;
  if (tentativa.tipo === 'cancelar') {
    return (
      uuid.test(tentativa.id) &&
      'motivo' in corpo &&
      typeof corpo.motivo === 'string' &&
      Object.keys(corpo).length === 1
    );
  }
  const dataEMeioValidos = 'data' in corpo && typeof corpo.data === 'string' &&
    dataCivilValida(corpo.data) && meiosFinanceiros.includes(corpo.meio);
  if (tentativa.tipo === 'quitar')
    return uuid.test(tentativa.id) && dataEMeioValidos && Object.keys(corpo).length === 2;
  if (!('valorCentavos' in corpo) || typeof corpo.valorCentavos !== 'string' ||
      !/^\d{1,19}$/.test(corpo.valorCentavos)) return false;
  if (tentativa.tipo === 'criar' || tentativa.tipo === 'criar-pendente') {
    const criacao = tentativa.corpo;
    const campos = ['tipo', 'categoria', 'descricao', 'valorCentavos', 'contraparte', 'observacoes'];
    const pendente = tentativa.tipo === 'criar-pendente';
    return typeof criacao.categoria === 'string' && typeof criacao.descricao === 'string' &&
      ['Entrada', 'Saida'].includes(criacao.tipo) &&
      (criacao.contraparte === undefined || typeof criacao.contraparte === 'string') &&
      (criacao.observacoes === undefined || typeof criacao.observacoes === 'string') &&
      Object.keys(criacao).every(campo => campos.includes(campo) ||
        (pendente ? campo === 'vencimento' : ['data', 'meio'].includes(campo))) &&
      (pendente ? typeof tentativa.corpo.vencimento === 'string' &&
        dataCivilValida(tentativa.corpo.vencimento) : dataEMeioValidos);
  }
  return (
    tentativa.tipo === 'pagar' && dataEMeioValidos &&
    uuid.test(tentativa.id) &&
    'referencia' in corpo &&
    (corpo.referencia === null || typeof corpo.referencia === 'string') &&
    Object.keys(corpo).length === 4
  );
}

@Component({
  imports: [FormatoInputDirective, AdminDevolucoesPendentesComponent,
    AdminWorkspaceComponent,
    FormsModule,
    DatePipe,
    AdminMovimentacoesFinanceirasComponent,
    AdminVisaoFinanceiraComponent,
    AdminContasEmAbertoComponent,
  ],
  templateUrl: './admin-financeiro.component.html',
  styleUrl: './admin-financeiro.component.css',
})
export class AdminFinanceiroComponent {
  private readonly api = inject(FinanceiroService);
  private readonly comprasApi = inject(ComprasMateriasPrimasService);
  private readonly auth = inject(AdminAuthService);
  private readonly store = inject(OperacaoPendenteStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroy = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);
  private readonly injector = inject(Injector);
  private readonly tituloFormulario = viewChild<ElementRef<HTMLElement>>('tituloFormulario');
  private chaveStorage = '';

  protected secao: 'visao' | 'movimentacoes' | 'lancamentos' | 'compras' | 'contas' = 'visao';
  protected movimentacoesAbertas = false;
  protected revisaoFinanceira = 0;
  private compraUrlPendente: string | null | undefined;

  protected sessaoConfirmada = false;
  protected lista: LancamentoFinanceiro[] = [];
  protected compras: ResumoCompra[] = [];
  protected compraSelecionada = '';
  protected compra: CompraFinanceira | null = null;
  protected detalhe: LancamentoFinanceiro | null = null;
  protected pagamentos: PagamentoFornecedor[] = [];
  protected pagina = 1;
  protected paginaPagamentos = 1;
  protected ocupado = false;
  protected carregado = false;
  protected erro = '';
  protected sucesso = '';
  protected pendente: TentativaFinanceira | null = null;
  protected armazenamentoInvalido = false;
  protected tentativaAusente = false;
  protected conflitoNoReenvio = false;
  protected confirmarDescarte = false;
  protected formulario: 'criar' | 'cancelar' | 'pagar' | 'quitar' | null = null;
  protected tipo: 'Entrada' | 'Saida' = 'Entrada';
  protected inicial: 'realizado' | 'pendente' = 'realizado';
  protected vencimento = '';
  protected contraparte = '';
  protected observacoes = '';
  protected categoria = '';
  protected descricao = '';
  protected valor = '';
  protected data = hoje();
  protected meio: MeioFinanceiro = 'Pix';
  protected motivo = '';
  protected referencia = '';
  protected confirmacao = false;
  protected readonly meios = meiosFinanceiros;
  protected readonly situacoes = {
    Cancelada: 'Cancelada',
    ValorAConferir: 'Valor a conferir',
    Quitada: 'Quitada',
    Pendente: 'Pendente',
    Parcial: 'Parcialmente paga',
  };

  constructor() {
    this.auth
      .getCurrentSession()
      .pipe(takeUntilDestroyed(this.destroy))
      .subscribe({
        next: (sessao) => {
          if (!sessao) {
            void this.router.navigateByUrl('/admin/login');
            return;
          }
          this.chaveStorage = 'xaquiamuni:financeiro:v1:' + sessao.userId;
          this.sessaoConfirmada = true;
          try {
            const texto = this.store.ler(this.chaveStorage);
            if (texto) {
              const tentativa = JSON.parse(texto) as TentativaFinanceira;
              if (!tentativaIntegra(tentativa)) {
                this.armazenamentoInvalido = true;
              } else {
                this.pendente = tentativa;
              }
            }
          } catch {
            this.armazenamentoInvalido = true;
          }
          if (this.pendente) {
            this.secao = this.pendente.tipo === 'pagar' ? 'compras' : 'lancamentos';
          }
          this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroy)).subscribe((params) => {
            if (!this.pendente && params.get('secao') === 'contas' && !params.get('compra')) {
              this.secao = 'contas';
              this.formulario = null;
            } else if (this.secao === 'contas' && params.get('secao') !== 'contas') {
              this.secao = 'visao';
            }
            this.compraUrlPendente = params.get('compra');
            this.sincronizarCompra();
          });
          if (this.pendente) this.conferir();
          this.cdr.markForCheck();
        },
        error: (erro) => {
          this.erro = this.mensagem(erro);
          this.cdr.markForCheck();
        },
      });
  }

  protected mudarSecao(secao: 'visao' | 'movimentacoes' | 'lancamentos' | 'compras' | 'contas'): void {
    this.secao = secao;
    this.detalhe = this.compra = null;
    this.compraSelecionada = '';
    this.formulario = null;
    if (secao === 'visao' || secao === 'movimentacoes') {
      if (secao === 'movimentacoes') this.movimentacoesAbertas = this.sessaoConfirmada;
      this.erro = this.sucesso = '';
    } else this.carregar();
    if (secao === 'contas' || this.route.snapshot.queryParamMap.get('secao') === 'contas') {
      void this.router.navigate([], { relativeTo: this.route,
        queryParams: { compra: null, secao: secao === 'contas' ? 'contas' : null,
          direcao: null, classificacao: null, origem: null }, queryParamsHandling: 'merge' });
    } else this.atualizarUrlCompra(null);
  }

  protected abrirConta(conta: ContaEmAberto): void {
    if (conta.origem === 'VendaExterna') {
      void this.router.navigate(['/admin/vendas-externas', conta.id]);
      return;
    }
    this.abrirOrigem({ secao: conta.origem === 'Compra' ? 'compras' : 'lancamentos', id: conta.id });
  }

  protected abrirOrigem(recurso: { secao: 'lancamentos' | 'compras'; id: string }): void {
    this.secao = recurso.secao;
    if (recurso.secao === 'lancamentos' && this.route.snapshot.queryParamMap.get('secao') === 'contas') {
      void this.router.navigate([], { relativeTo: this.route, queryParamsHandling: 'merge',
        queryParams: { secao: null, direcao: null, classificacao: null, origem: null,
          compra: null } });
    }
    if (recurso.secao === 'lancamentos') {
      this.atualizarUrlCompra(null);
      this.abrirLancamento(recurso.id);
    } else this.abrirCompra(recurso.id);
  }

  protected carregar(pagina = this.pagina): void {
    if (this.secao !== 'lancamentos' && this.secao !== 'compras') return;
    this.carregado = false;
    if (this.secao === 'compras') {
      this.executar(this.comprasApi.listar(), (compras) => {
        this.compras = compras;
        this.carregado = true;
      });
    } else {
      this.executar(this.api.lancamentos(pagina), (lista) => {
        this.lista = lista;
        this.pagina = pagina;
        this.carregado = true;
      });
    }
  }

  protected abrirLancamento(id: string): void {
    this.executar(this.api.lancamento(id), (dados) => {
      this.detalhe = dados;
      this.formulario = null;
    });
  }

  protected voltarLancamentos(): void {
    this.detalhe = null;
    this.formulario = null;
    this.carregar();
  }

  protected abrirCompra(id = this.compraSelecionada, pagina = 1, preservarMensagem = false): void {
    if (!id || this.ocupado) return;
    if (id !== this.compraSelecionada) {
      this.compra = null;
      this.formulario = null;
    }
    this.compraSelecionada = id;
    this.atualizarUrlCompra(id);
    this.executar(
      forkJoin({ compra: this.api.compra(id), pagamentos: this.api.pagamentos(id, pagina) }),
      (dados) => {
        this.compra = dados.compra;
        this.pagamentos = dados.pagamentos;
        this.paginaPagamentos = pagina;
      },
      undefined,
      preservarMensagem,
    );
  }

  private atualizarUrlCompra(id: string | null): void {
    if (this.route.snapshot.queryParamMap.get('compra') === id) return;
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: id ? { compra: id, secao: null, direcao: null, classificacao: null, origem: null } : { compra: null },
      queryParamsHandling: 'merge',
    });
  }

  private sincronizarCompra(): void {
    if (this.ocupado || this.pendente || this.compraUrlPendente === undefined) return;
    const id = this.compraUrlPendente;
    this.compraUrlPendente = undefined;
    if (id && uuid.test(id)) {
      if (this.secao === 'compras' && this.compraSelecionada === id) return;
      this.secao = 'compras';
      this.detalhe = null;
      this.abrirCompra(id);
    } else if (this.compraSelecionada) {
      this.mudarSecao('visao');
    }
    this.cdr.markForCheck();
  }

  protected abrirFormulario(tipo: 'criar' | 'cancelar' | 'pagar' | 'quitar'): void {
    this.formulario = tipo;
    this.tipo = 'Entrada';
    this.inicial = 'realizado';
    this.contraparte = this.observacoes = this.vencimento = '';
    this.categoria = this.descricao = this.valor = this.motivo = this.referencia = '';
    this.meio = 'Pix';
    this.data = hoje();
    this.confirmacao = false;
    afterNextRender(() => this.tituloFormulario()?.nativeElement.focus(), {
      injector: this.injector,
    });
  }

  protected preencherSaldo(): void {
    if (this.compra?.saldoCentavos)
      this.valor = decimalTexto(BigInt(this.compra.saldoCentavos), 2).replace('.', ',');
  }

  protected salvar(): void {
    if (this.ocupado || this.pendente || this.armazenamentoInvalido || !this.chaveStorage) return;
    let comando: ComandoFinanceiro;
    if (this.formulario === 'cancelar') {
      if (!this.detalhe || this.detalhe.quitadoEmUtc || !this.confirmacao || !this.motivo.trim()) {
        this.erro = 'Informe o motivo e confirme o cancelamento.';
        return;
      }
      comando = { tipo: 'cancelar', id: this.detalhe.id, corpo: { motivo: this.motivo.trim() } };
    } else if (this.formulario === 'quitar') {
      if (!this.detalhe || !this.emAberto(this.detalhe) || !this.confirmacao || !dataCivilValida(this.data)) {
        this.erro = 'Informe uma data efetiva válida e confirme a quitação integral.';
        return;
      }
      comando = { tipo: 'quitar', id: this.detalhe.id, corpo: { data: this.data, meio: this.meio } };
    } else {
      const valor = centavosFinanceiros(this.valor);
      const criandoPendente = this.formulario === 'criar' && this.inicial === 'pendente';
      if (criandoPendente && !dataCivilValida(this.vencimento)) {
        this.erro = 'Informe um vencimento válido.';
        return;
      }
      if (valor === null || (!criandoPendente && !dataCivilValida(this.data))) {
        this.erro = 'Informe um valor positivo, com até duas casas decimais, e uma data válida.';
        return;
      }
      const movimento = { valorCentavos: valor.toString(), data: this.data, meio: this.meio };
      if (this.formulario === 'pagar') {
        if (!this.compra || !this.podePagar() || valor > BigInt(this.compra.saldoCentavos!)) {
          this.erro = 'O valor deve ser menor ou igual ao saldo da compra.';
          return;
        }
        comando = {
          tipo: 'pagar',
          id: this.compra.compraId,
          corpo: { ...movimento, referencia: this.referencia.trim() || null },
        };
      } else {
        if (!this.categoria.trim() || !this.descricao.trim()) {
          this.erro = 'Informe a categoria e a descrição.';
          return;
        }
        const comum = {
          valorCentavos: valor.toString(), tipo: this.tipo, categoria: this.categoria.trim(),
          descricao: this.descricao.trim(),
          ...(this.contraparte.trim() ? { contraparte: this.contraparte.trim() } : {}),
          ...(this.observacoes.trim() ? { observacoes: this.observacoes.trim() } : {}),
        };
        comando = criandoPendente
          ? { tipo: 'criar-pendente', corpo: { ...comum, vencimento: this.vencimento } }
          : { tipo: 'criar', corpo: { ...comum, data: this.data, meio: this.meio } };
      }
    }
    const chave = this.store.criarChaveIdempotencia();
    if (!chave || !this.store.salvar(this.chaveStorage, { ...comando, chave })) {
      this.erro = 'Não foi possível guardar a tentativa nesta aba. A operação não foi enviada.';
      return;
    }
    this.pendente = { ...comando, chave };
    this.enviar(this.pendente, false);
  }

  protected podePagar(): boolean {
    return (
      !!this.compra &&
      this.compra.situacaoFinanceira !== 'Cancelada' &&
      this.compra.saldoCentavos !== null &&
      BigInt(this.compra.saldoCentavos) > 0n
    );
  }

  protected conferir(): void {
    const tentativa = this.pendente;
    if (!tentativa || this.ocupado) return;
    this.tentativaAusente = false;
    this.executar(
      this.api.consultarTentativa(tentativa.chave),
      (confirmada) => {
        if (
          confirmada.operacao !== tentativa.tipo ||
          ('id' in tentativa && confirmada.recursoId !== tentativa.id)
        ) {
          this.erro =
            'A chave corresponde a outra operação. Confira o histórico antes de continuar.';
          return;
        }
        this.revisaoFinanceira++;
        this.compraUrlPendente = undefined;
        if (!this.limpar()) return;
        this.formulario = null;
        this.sucesso = 'Operação recuperada e confirmada pelo servidor.';
        if (confirmada.operacao === 'pagar') {
          this.secao = 'compras';
          this.abrirCompra(confirmada.recursoId, 1, true);
        } else {
          this.secao = 'lancamentos';
          this.atualizarUrlCompra(null);
          this.detalhe = confirmada.resultado;
          this.executar(
            this.api.lancamento(confirmada.recursoId),
            (dados) => {
              this.detalhe = dados;
            },
            undefined,
            true,
          );
        }
      },
      (falha) => {
        if (falha instanceof HttpErrorResponse && falha.status === 404) {
          this.erro = '';
          this.tentativaAusente = !this.conflitoNoReenvio;
          if (this.conflitoNoReenvio && 'id' in tentativa) {
            this.erro = 'A tentativa não foi gravada e o lançamento mudou. Confira o estado atual antes de descartar a tentativa.';
            this.executar(this.api.lancamento(tentativa.id), dados => this.detalhe = dados, undefined, true);
          }
        }
      },
    );
  }

  protected reenviar(): void {
    const tentativa = this.pendente;
    if (!tentativa || !this.tentativaAusente || this.ocupado) return;
    try {
      if (
        JSON.stringify(JSON.parse(this.store.ler(this.chaveStorage) ?? 'null')) ===
        JSON.stringify(tentativa)
      ) {
        this.enviar(tentativa, true);
        return;
      }
    } catch {
      /* O conte?do original ficou indispon?vel. */
    }
    this.pendente = null;
    this.armazenamentoInvalido = true;
    this.tentativaAusente = false;
  }

  protected descartar(): void {
    if (this.confirmarDescarte && this.limpar()) {
      this.formulario = null;
      if (this.secao === 'compras' && this.compraSelecionada) this.abrirCompra();
      else this.carregar();
    }
  }

  private enviar(tentativa: TentativaFinanceira, reenvio: boolean): void {
    this.tentativaAusente = false;
    this.executar(
      this.api.enviar(tentativa),
      (dados) => {
        this.revisaoFinanceira++;
        this.limpar();
        this.formulario = null;
        this.sucesso = 'Operação confirmada pelo servidor.';
        if (tentativa.tipo === 'pagar') {
          this.abrirCompra(tentativa.id, 1, true);
        } else if ('tipo' in dados) {
          this.detalhe = dados;
        }
      },
      (falha) => {
        if (falha instanceof HttpErrorResponse && falha.status === 409 &&
            (tentativa.tipo === 'quitar' || tentativa.tipo === 'cancelar')) {
          this.formulario = null;
          this.detalhe = null;
          this.revisaoFinanceira++;
          if (reenvio) {
            this.conflitoNoReenvio = true;
            this.conferir();
          } else if (this.limpar()) {
            this.executar(this.api.lancamento(tentativa.id), dados => this.detalhe = dados, undefined, true);
          }
          return;
        }
        if (
          falha instanceof HttpErrorResponse &&
          !reenvio &&
          [400, 404, 409].includes(falha.status)
        ) {
          this.limpar();
          if (tentativa.tipo === 'pagar' && falha.status === 409) {
            this.formulario = null;
            this.abrirCompra(tentativa.id, 1, true);
          }
        }
      },
    );
  }

  private limpar(): boolean {
    if (!this.store.remover(this.chaveStorage)) {
      this.erro = 'Não foi possível remover a tentativa guardada nesta aba.';
      return false;
    }
    this.pendente = null;
    this.conflitoNoReenvio = false;
    this.armazenamentoInvalido = this.tentativaAusente = this.confirmarDescarte = false;
    return true;
  }

  private executar<T>(
    request: Observable<T>,
    proximo: (dados: T) => void,
    falha?: (erro: unknown) => void,
    preservarMensagem = false,
  ): void {
    if (this.ocupado) return;
    this.ocupado = true;
    if (!preservarMensagem) this.erro = this.sucesso = '';
    request.pipe(takeUntilDestroyed(this.destroy)).subscribe({
      next: (dados) => {
        this.ocupado = false;
        proximo(dados);
        this.sincronizarCompra();
        this.cdr.markForCheck();
      },
      error: (erro) => {
        this.ocupado = false;
        this.erro = this.mensagem(erro);
        falha?.(erro);
        this.sincronizarCompra();
        this.cdr.markForCheck();
      },
    });
  }

  private mensagem(erro: unknown): string {
    if (!(erro instanceof HttpErrorResponse))
      return 'Não foi possível concluir a consulta ou operação.';
    if (erro.status === 401) {
      void this.router.navigateByUrl('/admin/login');
      return 'Sua sessão expirou.';
    }
    if (erro.status === 403)
      return 'Acesso negado. Confira a sessão administrativa e tente novamente.';
    if (erro.status === 404) return 'Registro não encontrado.';
    if (erro.status === 503 || erro.status === 0)
      return 'Serviço indisponível ou conexão interrompida. Confira o estado antes de tentar novamente.';
    if (erro.status === 400)
      return erro.error?.errors?.financeiro?.[0] ?? 'Confira os dados informados.';
    if (erro.status === 409)
      return erro.error?.detail ?? 'Os dados mudaram. Confira a situação atual.';
    return 'Não foi possível confirmar a operação. Consulte o estado no servidor.';
  }

  protected moeda(valor: string | null): string {
    return valor === null ? 'Valor a conferir' : exibirReais(BigInt(valor));
  }
  protected emAberto(item: LancamentoFinanceiro): boolean {
    return item.situacao === 'Pendente';
  }
  protected situacaoLancamento(item: LancamentoFinanceiro): string {
    return item.situacao ?? (item.canceladoEmUtc ? 'Cancelado' : 'Ativo');
  }
  protected civil(valor: string | null | undefined): string {
    return valor ? valor.split('-').reverse().join('/') : '—';
  }
  protected rotuloMeio(meio: MeioFinanceiro | null): string {
    return meio === 'Cartao' ? 'Cartão' : meio === 'Transferencia' ? 'Transferência' : meio ?? '—';
  }
}
