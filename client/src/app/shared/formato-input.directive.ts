import { Directive, ElementRef, forwardRef, inject, input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

export function moedaDigitada(texto: string, colado = false): string {
  const valor = texto.trim();
  if (!valor) return '';
  if (colado || !valor.startsWith('R$')) {
    const brasileiro = /^(?:R\$\s*)?(-?\d{1,3}(?:\.\d{3})+|-?\d+),(\d+)$/.exec(valor);
    if (brasileiro) return brasileiro[1].replaceAll('.', '') + ',' + brasileiro[2];
    if (!colado && /^-?\d+\.\d+$/.test(valor)) return valor.replace('.', ',');
  }
  const digitos = valor.replace(/\D/g, '').replace(/^0+(?=\d)/, '');
  return digitos ? digitos.padStart(3, '0').replace(/(\d{2})$/, ',$1') : '';
}

export function exibirMoeda(texto: string): string {
  const valor = /^(-?\d+)(?:[.,](\d+))?$/.exec(texto);
  if (!valor) return texto;
  return 'R$ ' + valor[1].replace(/\B(?=(\d{3})+(?!\d))/g, '.')
    + ',' + (valor[2] ?? '').padEnd(2, '0');
}

export function formatarTelefone(texto: string): string {
  if (!/^[0-9 +().-]*$/.test(texto)) return texto;
  const digitos = texto.replace(/\D/g, '');
  const internacional = texto.trim().startsWith('+')
    || (digitos.startsWith('55') && [12, 13].includes(digitos.length));
  if (internacional && !digitos.startsWith('55')) return texto;
  const nacional = internacional ? digitos.slice(2) : digitos;
  if (nacional.length > 11 || (internacional && nacional.length < 10)) return texto;
  if (!nacional) return '';
  if (nacional.length <= 2) return '(' + nacional;
  const local = nacional.slice(2);
  const corte = local.length > 8 ? 5 : 4;
  return (internacional ? '+55 ' : '') + '(' + nacional.slice(0, 2) + ') '
    + local.slice(0, corte) + (local.length > corte ? '-' + local.slice(corte) : '');
}

function normalizarTelefone(texto: string): string {
  const digitos = texto.replace(/\D/g, '');
  if (!/^[0-9 +().-]*$/.test(texto)) return texto;
  if (digitos.startsWith('55') && [12, 13].includes(digitos.length)) return '+' + digitos;
  if (texto.includes('+') || digitos.length > 11) return texto;
  return digitos;
}

@Directive({
  selector: 'input[appFormato]',
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => FormatoInputDirective), multi: true }],
  host: { '(beforeinput)': 'apagar($event)', '(input)': 'editar()', '(paste)': 'colar($event)', '(blur)': 'tocado()' },
})
export class FormatoInputDirective implements ControlValueAccessor {
  readonly appFormato = input.required<'moeda' | 'decimal' | 'telefone' | 'telefone-pix'>();
  private readonly campo = inject(ElementRef<HTMLInputElement>).nativeElement;
  private mudou: (valor: string) => void = () => {};
  protected tocado: () => void = () => {};

  writeValue(valor: string | null): void {
    this.campo.value = this.exibir(valor ?? '');
  }

  registerOnChange(fn: (valor: string) => void): void { this.mudou = fn; }
  registerOnTouched(fn: () => void): void { this.tocado = fn; }
  setDisabledState(desabilitado: boolean): void { this.campo.disabled = desabilitado; }

  protected editar(): void {
    this.atualizar(this.campo.value, this.campo.selectionStart ?? this.campo.value.length);
  }

  protected apagar(evento: InputEvent): void {
    if (this.appFormato() === 'decimal' || this.campo.readOnly) return;
    const cursor = this.campo.selectionStart;
    if (cursor === null || cursor !== this.campo.selectionEnd) return;
    const texto = this.campo.value;
    const anterior = evento.inputType === 'deleteContentBackward';
    if (!anterior && evento.inputType !== 'deleteContentForward') return;
    let indice = anterior ? cursor - 1 : cursor;
    if (/\d/.test(texto[indice] ?? '')) return;
    while (indice >= 0 && indice < texto.length && !/\d/.test(texto[indice])) {
      indice += anterior ? -1 : 1;
    }
    if (indice < 0 || indice >= texto.length) return;
    evento.preventDefault();
    this.atualizar(texto.slice(0, indice) + texto.slice(indice + 1), indice);
  }

  protected colar(evento: ClipboardEvent): void {
    const colado = evento.clipboardData?.getData('text');
    if (!colado || this.campo.readOnly || this.appFormato() !== 'moeda' || !/[,]|R\$/.test(colado)) return;
    if (this.campo.selectionStart !== 0 || this.campo.selectionEnd !== this.campo.value.length) return;
    evento.preventDefault();
    this.atualizar(colado, colado.length, true);
  }

  private atualizar(texto: string, cursor: number, colado = false): void {
    const tipo = this.appFormato();
    const valor = tipo === 'moeda' ? moedaDigitada(texto, colado)
      : tipo === 'telefone' ? normalizarTelefone(texto)
      : tipo === 'telefone-pix' && /^\+[1-9][0-9 ().-]*$/.test(texto)
        ? '+' + texto.replace(/\D/g, '') : texto;
    const exibido = this.exibir(valor);
    this.campo.value = exibido;
    this.mudou(valor);
    const depois = texto.slice(cursor).replace(/\D/g, '').length;
    let posicao = exibido.length;
    let restantes = depois;
    while (restantes > 0 && posicao > 0) {
      if (/\d/.test(exibido[--posicao])) restantes--;
    }
    this.campo.setSelectionRange(posicao, posicao);
  }

  private exibir(valor: string): string {
    return this.appFormato() === 'moeda' ? exibirMoeda(valor)
      : this.appFormato() === 'telefone' || (this.appFormato() === 'telefone-pix' && valor.startsWith('+'))
        ? formatarTelefone(valor) : valor;
  }
}
