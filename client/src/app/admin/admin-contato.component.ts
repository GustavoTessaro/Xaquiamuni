import { formatarTelefone } from '../shared/formato-input.directive';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { firstValueFrom } from 'rxjs';
import { AtendimentoService, ContatoLojaAdmin } from '../core/atendimento.service';
import { linkWhatsApp, normalizarEmailComercial } from '../public-store/contato-loja.component';
import { AdminWorkspaceComponent } from './admin-workspace.component';

type Canal = 'whatsapp' | 'email';
type Envio = { canal: Canal; corpo: object; chave: string };

@Component({
  selector: 'app-admin-contato',
  imports: [AdminWorkspaceComponent, FormsModule],
  templateUrl: './admin-contato.component.html',
  styleUrl: './admin-atendimento.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AdminContatoComponent {
  private readonly api = inject(AtendimentoService);
  private readonly salvo = signal<ContatoLojaAdmin | null>(null);
  protected readonly rascunho = signal<ContatoLojaAdmin | null>(null);
  protected readonly ocupado = signal(false);
  protected readonly conflito = signal(false);
  protected readonly tentativa = signal<Envio | null>(null);
  protected readonly erro = signal('');
  protected readonly erroEmail = signal('');
  protected readonly erroWhatsApp = signal('');
  protected readonly sucesso = signal('');
  protected readonly pendente = computed(() => JSON.stringify(this.salvo()) !== JSON.stringify(this.rascunho()));
  protected readonly previewEmail = computed(() => {
    const dados = this.rascunho();
    return dados?.emailComercialHabilitado ? normalizarEmailComercial(dados.emailComercial) : null;
  });
  protected readonly previewWhatsApp = computed(() => {
    const dados = this.rascunho();
    return dados?.whatsAppConfirmado && dados.whatsAppHabilitado &&
      linkWhatsApp((dados.whatsApp ?? '').replace(/[ ().-]/g, '')) ? dados.whatsApp : null;
  });

  protected readonly modoInternacional = signal<boolean | null>(null);
  protected readonly internacional = computed(() => this.modoInternacional()
    ?? (!!this.rascunho()?.whatsApp && !this.rascunho()?.whatsApp?.startsWith('+55')));
  protected readonly numeroBrasil = computed(() => {
    const numero = this.rascunho()?.whatsApp;
    return numero?.startsWith('+55') ? numero : '';
  });
  protected readonly formatarTelefone = formatarTelefone;

  protected editarWhatsApp(texto: string, parte: 'ddd' | 'local' | 'internacional'): void {
    const atual = this.rascunho()?.whatsApp ?? '';
    const digitos = texto.replace(/[^0-9]/g, '');
    let numero: string | null;
    if (parte === 'internacional' || texto.trim().startsWith('+')) {
      numero = texto.trim() || null;
      if (numero?.startsWith('+55')) this.modoInternacional.set(false);
      else if (numero) this.modoInternacional.set(true);
    } else {
      const ddd = parte === 'ddd' ? digitos : this.numeroBrasil().slice(3, 5).trim();
      const local = parte === 'local' ? digitos : this.numeroBrasil().slice(5);
      numero = ddd || local ? '+55' + ddd.padEnd(2, ' ') + local : null;
    }
    const normalizado = numero && /^\+[1-9][0-9 ().-]*$/.test(numero)
      ? '+' + numero.replace(/[^0-9]/g, '') : numero;
    const completo = numero?.includes(' ') && parte !== 'internacional' && !texto.trim().startsWith('+')
      ? numero : normalizado;
    if (completo === (atual || null)) return;
    const salvo = this.salvo();
    if (completo === salvo?.whatsApp) {
      this.alterar({ whatsApp: completo, whatsAppConfirmado: salvo.whatsAppConfirmado,
        whatsAppHabilitado: salvo.whatsAppHabilitado });
    } else {
      this.alterar({ whatsApp: completo, whatsAppConfirmado: false, whatsAppHabilitado: false });
    }
  }

  protected formatarLocal(numero: string): string {
    const corte = numero.length > 8 ? 5 : 4;
    return numero.length > corte ? numero.slice(0, corte) + '-' + numero.slice(corte) : numero;
  }

  protected colarWhatsApp(evento: ClipboardEvent): void {
    const texto = evento.clipboardData?.getData('text')?.trim() ?? '';
    const digitos = texto.replace(/[^0-9]/g, '');
    if (texto.startsWith('+') || digitos.length >= 10) {
      evento.preventDefault();
      const completo = texto.startsWith('+') ? texto : digitos.length <= 11 ? '+55' + digitos : '+' + digitos;
      this.editarWhatsApp(completo, 'internacional');
    }
  }

  constructor() { void this.recarregar(); }

  protected alterar(patch: Partial<ContatoLojaAdmin>): void {
    this.rascunho.update(dados => dados && { ...dados, ...patch });
    this.erroEmail.set('');
    this.erroWhatsApp.set('');
  }

  protected async recarregar(): Promise<void> {
    if (this.ocupado() || this.tentativa()) return;
    if (this.pendente() && !window.confirm('Descartar as alterações ainda não salvas e carregar a configuração atual?')) return;
    this.ocupado.set(true);
    this.erro.set('');
    try {
      const atual = await firstValueFrom(this.api.contatoAdmin());
      this.modoInternacional.set(null);
      this.salvo.set(atual);
      this.rascunho.set(atual);
      this.conflito.set(false);
      this.sucesso.set('');
      this.erroEmail.set('');
      this.erroWhatsApp.set('');
    } catch {
      this.erro.set('Não foi possível carregar o contato da loja. Tente novamente.');
    } finally { this.ocupado.set(false); }
  }

  protected salvar(canal: Canal): void {
    const dados = this.rascunho();
    if (!dados || this.ocupado() || this.conflito() || this.tentativa()) return;
    const revisao = dados.revisao;
    let corpo: object;
    if (canal === 'email') {
      const endereco = normalizarEmailComercial(dados.emailComercial);
      if (!endereco && (dados.emailComercial?.replace(/^ +| +$/g, '') || dados.emailComercialHabilitado)) {
        this.erroEmail.set('Informe um e-mail comercial válido para salvar.');
        return;
      }
      corpo = { endereco, habilitado: dados.emailComercialHabilitado, revisao };
    } else {
      if (dados.whatsApp?.startsWith('+55') && !/^\+55[1-9]{2}\d{8,9}$/.test(dados.whatsApp)) {
        this.erroWhatsApp.set('Confira o DDD e o telefone completo.');
        return;
      }
      if (dados.whatsAppHabilitado && (!dados.whatsAppConfirmado || !dados.whatsApp?.trim())) {
        this.erroWhatsApp.set('Confira e confirme o número antes de publicá-lo.');
        return;
      }
      if (dados.whatsAppHabilitado && !window.confirm('Publicar este número de WhatsApp na loja?')) return;
      corpo = { numero: dados.whatsApp?.trim() || null, confirmado: dados.whatsAppConfirmado,
        habilitado: dados.whatsAppHabilitado, revisao };
    }
    void this.enviar({ canal, corpo, chave: crypto.randomUUID() });
  }

  protected async enviar(tentativa: Envio): Promise<void> {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    this.tentativa.set(tentativa);
    this.erro.set('');
    this.sucesso.set('');
    const email = tentativa.canal === 'email';
    try {
      const atual = await firstValueFrom(this.api.escrever<ContatoLojaAdmin>('PUT',
        email ? '/contato/email' : '/whatsapp', tentativa.corpo, tentativa.chave));
      const patch = email
        ? { emailComercial: atual.emailComercial, emailComercialHabilitado: atual.emailComercialHabilitado }
        : { whatsApp: atual.whatsApp, whatsAppConfirmado: atual.whatsAppConfirmado, whatsAppHabilitado: atual.whatsAppHabilitado };
      const revisao = atual.revisao;
      this.rascunho.update(dados => dados && { ...dados, ...patch, revisao });
      this.salvo.update(dados => dados && { ...dados, ...patch, revisao });
      this.tentativa.set(null);
      this.sucesso.set(email ? 'E-mail comercial salvo.' : 'WhatsApp salvo.');
    } catch (falha) {
      if (falha instanceof HttpErrorResponse && falha.status >= 400 && falha.status < 500 && falha.status !== 408) {
        this.tentativa.set(null);
        if (falha.status === 409) {
          this.conflito.set(true);
          this.erro.set('A configuração foi alterada. Recarregue os dados antes de salvar novamente.');
        } else {
          (email ? this.erroEmail : this.erroWhatsApp).set(
            falha.error?.errors?.atendimento?.[0] || 'Não foi possível salvar. Confira os dados e tente novamente.');
        }
      } else {
        this.erro.set('Não foi possível confirmar o salvamento. Use Recuperar salvamento para verificar a mesma tentativa.');
      }
    } finally { this.ocupado.set(false); }
  }
}
