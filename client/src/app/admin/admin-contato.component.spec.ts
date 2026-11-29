import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { linkEmailComercial, linkWhatsApp } from '../public-store/contato-loja.component';
import { AdminContatoComponent } from './admin-contato.component';

describe('Contato da loja', () => {
  const url = '/api/admin/loja/atendimento';
  const inicial = {
    whatsApp: '+555492560258', whatsAppConfirmado: true, whatsAppHabilitado: true,
    emailComercial: null, emailComercialHabilitado: false, revisao: 2,
  };

  it('valida a prévia e recupera o salvamento sem perder o rascunho do outro canal', async () => {
    TestBed.configureTestingModule({
      imports: [AdminContatoComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(AdminContatoComponent);
    const http = TestBed.inject(HttpTestingController);
    const root = fixture.nativeElement as HTMLElement;
    http.expectOne(url + '/contato').flush(inicial);
    await fixture.whenStable();
    fixture.detectChanges();
    const campo = (nome: string) => root.querySelector<HTMLInputElement>(`[name="${nome}"]`)!;
    const digitar = async (nome: string, valor: string) => {
      campo(nome).value = valor;
      campo(nome).dispatchEvent(new Event('input', { bubbles: true }));
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const submeter = () => root.querySelectorAll('form')[1].dispatchEvent(new Event('submit', { cancelable: true }));
    const email = () => {
      http.expectOne('/api/auth/csrf').flush({ requestToken: 'csrf' });
      return http.expectOne(url + '/contato/email');
    };
    await digitar('numero', '+5554999990000');
    expect(campo('publicado').checked).toBe(false);
    expect(root.textContent).toContain('WhatsApp aguarda confirmação');
    await digitar('emailComercial', 'a@example.com?bcc=b@example.com');
    campo('publicarEmail').click();
    submeter();
    expect(root.textContent).not.toContain('E-mail comercial · a@');
    http.expectNone('/api/auth/csrf');
    await digitar('emailComercial', 'loja+teste@EXAMPLE.COM');
    expect(root.textContent).toContain('Há alterações ainda não salvas');
    expect(root.textContent).toContain('E-mail comercial · loja+teste@example.com');
    submeter();
    submeter();
    const primeira = email();
    expect(primeira.request.body).toEqual({ endereco: 'loja+teste@example.com', habilitado: true, revisao: 2 });
    primeira.error(new ProgressEvent('error'));
    await fixture.whenStable();
    fixture.detectChanges();
    [...root.querySelectorAll('button')].find(item => item.textContent?.includes('Recuperar salvamento'))!.click();
    const replay = email();
    expect(replay.request.headers.get('Idempotency-Key')).toBe(primeira.request.headers.get('Idempotency-Key'));
    replay.flush({ ...inicial, emailComercial: 'loja+teste@example.com', emailComercialHabilitado: true, revisao: 3 });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(campo('ddd').value).toBe('54');
    expect(campo('numero').value).toBe('99999-0000');
    expect(root.textContent).toContain('E-mail comercial salvo.');
    http.verify();
  });

  it('mantém a confirmação do mesmo número e aceita DDD editável e telefone internacional', async () => {
    TestBed.configureTestingModule({
      imports: [AdminContatoComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    const fixture = TestBed.createComponent(AdminContatoComponent);
    const http = TestBed.inject(HttpTestingController);
    const root = fixture.nativeElement as HTMLElement;
    http.expectOne(url + '/contato').flush(inicial);
    await fixture.whenStable();
    fixture.detectChanges();
    const campo = (nome: string) => root.querySelector<HTMLInputElement>(`[name="${nome}"]`)!;
    const digitar = async (nome: string, texto: string) => {
      campo(nome).value = texto;
      campo(nome).dispatchEvent(new Event('input', { bubbles: true }));
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    };
    await digitar('numero', '+55 (54) 9256-0258');
    expect(campo('confirmado').checked).toBe(true);
    expect(campo('publicado').checked).toBe(true);
    campo('publicado').click();
    await digitar('numero', '+55 (54) 9256 0258');
    expect(campo('confirmado').checked).toBe(true);
    expect(campo('publicado').checked).toBe(false);
    await digitar('ddd', '51');
    expect(campo('confirmado').checked).toBe(false);
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    http.expectOne('/api/auth/csrf').flush({ requestToken: 'csrf' });
    const nacional = http.expectOne(url + '/whatsapp');
    expect(nacional.request.body).toEqual({ numero: '+555192560258', confirmado: false, habilitado: false, revisao: 2 });
    nacional.flush({ ...inicial, whatsApp: '+555192560258', whatsAppConfirmado: false, whatsAppHabilitado: false, revisao: 3 });
    await fixture.whenStable();
    fixture.detectChanges();
    campo('internacional').click();
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
    await digitar('numero', '+1 (212) 555-0100');
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    http.expectOne('/api/auth/csrf').flush({ requestToken: 'csrf' });
    const internacional = http.expectOne(url + '/whatsapp');
    expect(internacional.request.body.numero).toBe('+12125550100');
    expect(new URL(linkWhatsApp(internacional.request.body.numero)!).pathname).toBe('/12125550100');
    internacional.flush({ ...inicial, whatsApp: '+12125550100', revisao: 4 });
    await fixture.whenStable();
    http.verify();
  });

  it('cria somente destinos mailto seguros', () => {
    expect(linkEmailComercial('loja+teste@EXAMPLE.COM')).toBe('mailto:loja%2Bteste@example.com');
    for (const invalido of ['javascript:alert(1)', 'a%0A@example.com', 'a@example.com\r\n', 'a@example.com?bcc=x@example.com']) {
      expect(linkEmailComercial(invalido)).toBeNull();
    }
  });
});
