import { describe, expect, it } from 'vitest';
import {
  applyBrazilianPhoneMask,
  buildWhatsAppUrl,
  extractBrazilianPhoneDigits,
  formatDateTimePtBr
} from '@/utils/phoneMask';

describe('phoneMask utils', () => {
  it('extrai apenas dígitos e remove DDI 55 quando presente', () => {
    expect(extractBrazilianPhoneDigits('+55 (11) 98765-4321')).toBe('11987654321');
    expect(extractBrazilianPhoneDigits('+55 (21) 3456-7890')).toBe('2134567890');
    expect(extractBrazilianPhoneDigits('11 98765-4321')).toBe('11987654321');
    expect(extractBrazilianPhoneDigits('119876543219999')).toBe('11987654321');
  });

  it('aplica máscara dinâmica para fixo (10 dígitos) e celular (11 dígitos)', () => {
    expect(applyBrazilianPhoneMask('')).toBe('');
    expect(applyBrazilianPhoneMask('11')).toBe('(11');
    expect(applyBrazilianPhoneMask('113456')).toBe('(11) 3456');
    expect(applyBrazilianPhoneMask('1134567890')).toBe('(11) 3456-7890');
    expect(applyBrazilianPhoneMask('11987654321')).toBe('(11) 98765-4321');
  });

  it('gera URL direta do WhatsApp com DDI 55', () => {
    expect(buildWhatsAppUrl('(11) 98765-4321')).toBe('https://wa.me/5511987654321');
    expect(buildWhatsAppUrl('+55 21 3456-7890')).toBe('https://wa.me/552134567890');
  });

  it('formata data ISO em pt-BR e trata valores nulos/inválidos', () => {
    expect(formatDateTimePtBr(null)).toBe('—');
    expect(formatDateTimePtBr('data-invalida')).toBe('—');
    expect(formatDateTimePtBr('2026-12-07T15:30:00Z')).toMatch(/\d{2}\/\d{2}\/2026/);
  });
});
