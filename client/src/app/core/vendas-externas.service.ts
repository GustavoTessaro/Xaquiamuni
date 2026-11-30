import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { switchMap } from 'rxjs';
import { CsrfService } from './security/csrf.service';

export const canaisVenda = ['Presencial', 'Feira', 'WhatsApp', 'Outro'] as const;
export const meiosVenda = ['Pix', 'Dinheiro', 'Cartao', 'Outro'] as const;
export type CanalVenda = (typeof canaisVenda)[number];
export type MeioVenda = (typeof meiosVenda)[number];
export type EstadoVenda = 'Pendente' | 'Parcial' | 'Paga' | 'Cancelada' | 'ADevolver';
export type OperacaoVenda = 'criar' | 'receber' | 'cancelar' | 'editar' | 'corrigir-rec' | 'invalidar' | 'devolver';

export interface RecebimentoInput {
  valorCentavos: string;
  data: string;
  meio: MeioVenda;
}
export interface ItemVendaInput {
  produtoId: string;
  varianteId: string;
  quantidade: number;
  precoUnitarioCentavos: string;
  descontoCentavos: string;
}
export interface CriarVendaInput {
  canal: CanalVenda;
  descricaoCanal: string | null;
  dataVenda: string;
  comprador: string | null;
  vencimento: string | null;
  itens: ItemVendaInput[];
  recebimentoInicial: RecebimentoInput | null;
}
export interface ResumoVenda {
  id: string;
  versao: string;
  dataVenda: string;
  canal: CanalVenda;
  comprador?: string;
  situacao: 'Registrada' | 'Cancelada';
  situacaoPagamento: EstadoVenda;
  totalCentavos: string;
  recebidoCentavos: string;
  saldoCentavos: string;
}
export interface DetalheVenda {
  financeiro?: FinanceiroVenda;
  devolucoes?: DevolucaoVenda[];
  temCorrecoes?: boolean;
  itensHistoricos?: DetalheVenda['itens'];
  resumo: ResumoVenda;
  comprador: string | null;
  descricaoCanal: string | null;
  vencimento: string | null;
  canceladaEmUtc: string | null;
  motivoCancelamento: string | null;
  itens: (ItemVendaInput & {
    id: string;
    nomeProduto: string;
    nomeVariante: string;
    subtotalCentavos: string;
  })[];
  recebimentos: (RecebimentoInput & { id: string; invalidado?: boolean; substitutoId?: string;
    vinculadoADevolucao?: boolean })[];
  baixas: {
    itemId: string;
    loteId: string;
    movimentoId: string;
    quantidade: number;
    movimentoCancelamentoId: string | null;
  }[];
}
export interface FinanceiroVenda {
  recebidoCentavos: string;
  devolvidoCentavos: string;
  liquidoCentavos: string;
  aReceberCentavos: string;
  aDevolverCentavos: string;
}
export type DevolucaoVenda = RecebimentoInput & { id: string; referencia?: string; recebimentoId?: string };
export interface PendenciaDevolucao {
  vendaId: string;
  comprador: string | null;
  valorCentavos: string;
  desdeUtc: string | null;
}
export interface CorrigirVendaInput {
  dataVenda: string;
  canal: CanalVenda;
  descricaoCanal: string | null;
  comprador: string | null;
  vencimento: string | null;
  motivo: string;
  confirmaObrigacao?: boolean;
  itens?: { id: string; precoUnitarioCentavos: string; descontoCentavos: string }[];
  itensCorrigidos?: LinhaCorrigidaVendaInput[];
}
export type LinhaCorrigidaVendaInput = Pick<ItemVendaInput, 'quantidade' | 'precoUnitarioCentavos' | 'descontoCentavos'> &
  ({ id: string } | { produtoId: string; varianteId: string });
export type EstadoHistoricoVenda = Pick<ResumoVenda, 'dataVenda' | 'canal' | 'situacao' |
  'totalCentavos' | 'recebidoCentavos' | 'saldoCentavos'> &
  Pick<DetalheVenda, 'descricaoCanal' | 'comprador' | 'vencimento' | 'itens'> &
  Partial<Pick<DetalheVenda, 'financeiro' | 'recebimentos' | 'devolucoes'>>;
export interface RevisaoVenda {
  id: string;
  numero: number;
  tipo: string;
  motivo: string;
  autorId: string;
  registradaEmUtc: string;
  antes: EstadoHistoricoVenda;
  depois: EstadoHistoricoVenda;
  movimentos?: { tipo: 'Baixa' | 'Recomposicao'; movimentoId: string; itemId: string; loteId: string; quantidade: number }[];
}
export type TentativaVenda =
  | { tipo: 'criar'; chave: string; corpo: CriarVendaInput }
  | { tipo: 'editar'; chave: string; id: string; versao: string; corpo: CorrigirVendaInput }
  | { tipo: 'receber'; chave: string; id: string; versao: string; corpo: RecebimentoInput }
  | { tipo: 'cancelar'; chave: string; id: string; versao: string; corpo: { motivo: string;
      tipo?: string; retornoFisicoConfirmado?: boolean; confirmaObrigacao?: boolean } }
  | { tipo: 'corrigir-rec'; chave: string; id: string; versao: string; recebimento: string;
      corpo: RecebimentoInput & { motivo: string; confirmado: boolean; confirmaPeriodo: boolean } }
  | { tipo: 'invalidar'; chave: string; id: string; versao: string; recebimento: string;
      corpo: { motivo: string; confirmado: boolean } }
  | { tipo: 'devolver'; chave: string; id: string; versao: string;
      corpo: RecebimentoInput & { motivo: string; confirmado: boolean; referencia: string | null; recebimentoId: string | null } };

@Injectable({ providedIn: 'root' })
export class VendasExternasService {
  private readonly http = inject(HttpClient);
  private readonly csrf = inject(CsrfService);
  private readonly base = '/api/admin/vendas-externas';

  listar(canal: string, situacao: string, pagina: number) {
    let params = new HttpParams().set('pagina', pagina);
    if (canal) params = params.set('canal', canal);
    if (situacao === 'Cancelada') params = params.set('situacao', situacao);
    else if (situacao) params = params.set('pagamento', situacao);
    return this.http.get<ResumoVenda[]>(this.base, { params });
  }
  detalhe(id: string) {
    return this.http.get<DetalheVenda>(`${this.base}/${encodeURIComponent(id)}`);
  }
  devolucoesPendentes(pagina: number) {
    return this.http.get<{ itens: PendenciaDevolucao[]; temMais: boolean }>(
      this.base + '/devolucoes-pendentes', { params: { pagina } },
    );
  }
  historico(id: string, pagina: number) {
    return this.http.get<{ itens: RevisaoVenda[]; temMais: boolean }>(
      `${this.base}/${encodeURIComponent(id)}/historico`, { params: { pagina } },
    );
  }
  tentativa(chave: string, operacao: OperacaoVenda) {
    return this.http.get<ResumoVenda>(`${this.base}/tentativas/${encodeURIComponent(chave)}`, {
      params: { operacao },
    });
  }
  enviar(tentativa: TentativaVenda) {
    const recurso = tentativa.tipo === 'criar' ? this.base : `${this.base}/${encodeURIComponent(tentativa.id)}`;
    const url = tentativa.tipo === 'receber' ? recurso + '/recebimentos'
      : tentativa.tipo === 'cancelar' ? recurso + '/cancelar'
      : tentativa.tipo === 'devolver' ? recurso + '/devolucoes'
      : tentativa.tipo === 'corrigir-rec' || tentativa.tipo === 'invalidar'
        ? recurso + '/recebimentos/' + encodeURIComponent(tentativa.recebimento) +
          (tentativa.tipo === 'corrigir-rec' ? '/corrigir' : '/invalidar')
        : recurso;
    const versao = tentativa.tipo === 'criar' ? {} : { 'If-Match': `"${tentativa.versao}"` };
    return this.csrf.getRequestToken().pipe(
      switchMap(({ requestToken }) =>
        this.http.request<ResumoVenda>(tentativa.tipo === 'editar' ? 'PATCH' : 'POST', url, {
          body: tentativa.corpo,
          headers: { ...versao, 'X-XSRF-TOKEN': requestToken, 'Idempotency-Key': tentativa.chave } as Record<string, string>,
        }),
      ),
    );
  }
}
