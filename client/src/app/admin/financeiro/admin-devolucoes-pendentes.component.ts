import { DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { PendenciaDevolucao, VendasExternasService } from '../../core/vendas-externas.service';
import { exibirReais } from '../compras/compra-decimais';

@Component({
  selector: 'app-admin-devolucoes-pendentes',
  imports: [DatePipe, RouterLink],
  template: `
    <section class="space-y-3 rounded-lg border p-3" aria-labelledby="devolucoes-pendentes">
      <h2 id="devolucoes-pendentes" class="font-semibold">Valores a devolver</h2>
      <p>Estes valores ainda não saíram do caixa.</p>
      <button type="button" class="admin-button" [disabled]="carregando()" (click)="carregar(1)">Consultar devoluções pendentes</button>
      @if (carregando()) { <p role="status">Consultando devoluções…</p> }
      @if (erro()) { <p role="alert">Não foi possível consultar as devoluções. Tente novamente.</p> }
      @if (itens(); as lista) {
        <ul class="space-y-2">
          @for (linha of lista; track linha.vendaId) {
            <li class="rounded border p-2">
              <p class="break-words">{{ linha.comprador || 'Comprador não informado' }} · {{ moeda(linha.valorCentavos) }}</p>
              @if (linha.desdeUtc) { <p>Pendente desde {{ linha.desdeUtc | date:'dd/MM/yyyy HH:mm' }}</p> }
              <a class="underline" [routerLink]="['/admin/vendas-externas', linha.vendaId]">Abrir venda externa</a>
            </li>
          } @empty { <li>Nenhum valor pendente de devolução.</li> }
        </ul>
        @if (pagina > 1) { <button type="button" class="admin-button" [disabled]="carregando()" (click)="carregar(pagina - 1)">Anterior</button> }
        @if (temMais) { <button type="button" class="admin-button" [disabled]="carregando()" (click)="carregar(pagina + 1)">Próxima</button> }
      }
    </section>
  `,
})
export class AdminDevolucoesPendentesComponent {
  private readonly api = inject(VendasExternasService);
  private readonly destroy = inject(DestroyRef);
  protected readonly itens = signal<PendenciaDevolucao[] | null>(null);
  protected readonly erro = signal(false);
  protected readonly carregando = signal(false);
  protected pagina = 1;
  protected temMais = false;

  protected carregar(pagina: number): void {
    if (this.carregando()) return;
    this.erro.set(false);
    this.carregando.set(true);
    this.api.devolucoesPendentes(pagina).pipe(
      takeUntilDestroyed(this.destroy), finalize(() => this.carregando.set(false)),
    ).subscribe({
      next: resposta => {
        this.pagina = pagina;
        this.temMais = resposta.temMais;
        this.itens.set(resposta.itens);
      },
      error: () => this.erro.set(true),
    });
  }

  protected moeda(valor: string): string { return exibirReais(BigInt(valor)); }
}
