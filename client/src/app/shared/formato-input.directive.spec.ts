import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { exibirMoeda, FormatoInputDirective, formatarTelefone, moedaDigitada } from './formato-input.directive';

@Component({
  imports: [ReactiveFormsModule, FormatoInputDirective],
  template: '<input appFormato="moeda" [formControl]="valor">',
})
class Formulario {
  readonly valor = new FormControl('', { nonNullable: true });
}

describe('Formatos brasileiros', () => {
  it('mantem centavos, zero, vazio e precisao do texto recebido', () => {
    expect(moedaDigitada('')).toBe('');
    expect(moedaDigitada('0')).toBe('0,00');
    expect(moedaDigitada('100')).toBe('1,00');
    expect(exibirMoeda(moedaDigitada('123456'))).toBe('R$ 1.234,56');
    expect(exibirMoeda(moedaDigitada('R$ 123.456.789.012,34', true))).toBe('R$ 123.456.789.012,34');
    expect(exibirMoeda(moedaDigitada('R$ 1,234567', true))).toBe('R$ 1,234567');
  });

  it('formata fixo e celular preservando internacionais e dados legados', () => {
    expect(formatarTelefone('5433334444')).toBe('(54) 3333-4444');
    expect(formatarTelefone('54999999999')).toBe('(54) 99999-9999');
    expect(formatarTelefone('5554999999999')).toBe('+55 (54) 99999-9999');
    expect(formatarTelefone('+1 (212) 555-0100')).toBe('+1 (212) 555-0100');
    expect(formatarTelefone('1234567890123456')).toBe('1234567890123456');
    expect(formatarTelefone('')).toBe('');
  });

  it('integra escrita, digitacao progressiva, selecao e bloqueio ao Reactive Forms', () => {
    const fixture = TestBed.createComponent(Formulario);
    fixture.detectChanges();
    const input = fixture.nativeElement.querySelector('input') as HTMLInputElement;
    const controle = fixture.componentInstance.valor;
    for (const digito of '123') {
      input.value += digito;
      input.setSelectionRange(input.value.length, input.value.length);
      input.dispatchEvent(new Event('input'));
    }
    expect(input.value).toBe('R$ 1,23');
    expect(controle.value).toBe('1,23');
    controle.setValue('1234.56');
    expect(input.value).toBe('R$ 1.234,56');
    input.select();
    input.value = '';
    input.dispatchEvent(new Event('input'));
    expect(controle.value).toBe('');
    expect(input.value).toBe('');
    controle.disable();
    expect(input.disabled).toBe(true);
  });
});
