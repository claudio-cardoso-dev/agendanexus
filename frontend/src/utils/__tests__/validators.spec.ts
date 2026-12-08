import { AxiosError, type InternalAxiosRequestConfig } from 'axios';
import { describe, expect, it } from 'vitest';
import {
  parseApiError,
  validateBrazilianPhone,
  validateContactForm,
  validateEmail,
  validateName
} from '@/utils/validators';

describe('validators utils', () => {
  it('valida nome com mínimo de 3 e máximo de 150 caracteres', () => {
    expect(validateName('')).toBeDefined();
    expect(validateName('  Ab  ')).toBeDefined();
    expect(validateName('A'.repeat(151))).toBeDefined();
    expect(validateName('Ana')).toBeUndefined();
    expect(validateName('Maria Silva')).toBeUndefined();
  });

  it('valida formato de e-mail com domínio e TLD', () => {
    expect(validateEmail('')).toBeDefined();
    expect(validateEmail('invalido')).toBeDefined();
    expect(validateEmail('maria@dominio')).toBeDefined();
    expect(validateEmail('maria.silva@example.com')).toBeUndefined();
  });

  it('valida telefones brasileiros com DDDs oficiais da ANATEL', () => {
    expect(validateBrazilianPhone('(11) 98765-4321')).toBeUndefined();
    expect(validateBrazilianPhone('(21) 3456-7890')).toBeUndefined();
    expect(validateBrazilianPhone('+55 (31) 99123-4567')).toBeUndefined();

    expect(validateBrazilianPhone('')).toBeDefined();
    expect(validateBrazilianPhone('(00) 98765-4321')).toBeDefined();
    expect(validateBrazilianPhone('(20) 98765-4321')).toBeDefined();
    expect(validateBrazilianPhone('(11) 88765-4321')).toBeDefined();
    expect(validateBrazilianPhone('(11) 99999-9999')).toBeDefined();
    expect(validateBrazilianPhone('(11) 1234-5678')).toBeDefined();
  });

  it('valida formulário completo retornando erros agrupados', () => {
    const invalid = validateContactForm({
      name: 'Jo',
      email: 'errado',
      phone: '123',
      isActive: true,
      hasWhatsApp: false
    });

    expect(invalid.isValid).toBe(false);
    expect(invalid.errors.name).toBeDefined();
    expect(invalid.errors.email).toBeDefined();
    expect(invalid.errors.phone).toBeDefined();

    const valid = validateContactForm({
      name: 'Maria Silva',
      email: 'maria@example.com',
      phone: '(11) 98765-4321',
      isActive: true,
      hasWhatsApp: true
    });

    expect(valid.isValid).toBe(true);
    expect(valid.errors).toEqual({});
  });

  it('interpreta ProblemDetails 409 com erros de duplicidade por campo', () => {
    const axiosError = new AxiosError(
      'Conflict',
      'ERR_BAD_REQUEST',
      {} as InternalAxiosRequestConfig,
      undefined,
      {
        status: 409,
        statusText: 'Conflict',
        headers: {},
        config: {} as InternalAxiosRequestConfig,
        data: {
          title: 'Conflito de unicidade.',
          detail: 'Já existe um contato cadastrado com o e-mail ou telefone informado.',
          errors: {
            Email: ['Já existe um contato cadastrado com este e-mail.'],
            Phone: ['Já existe um contato cadastrado com este telefone.']
          }
        }
      }
    );

    const parsed = parseApiError(axiosError);

    expect(parsed.status).toBe(409);
    expect(parsed.summary).toBe('Conflito de unicidade.');
    expect(parsed.fieldErrors.email).toContain('e-mail');
    expect(parsed.fieldErrors.phone).toContain('telefone');
  });
});
