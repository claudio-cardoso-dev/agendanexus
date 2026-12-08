import axios from 'axios';
import type { ApiProblemDetails, ContactFormErrors, ContactFormPayload } from '@/types/contact';
import { extractBrazilianPhoneDigits } from '@/utils/phoneMask';

const VALID_BRAZILIAN_DDDS = new Set([
  '11', '12', '13', '14', '15', '16', '17', '18', '19',
  '21', '22', '24', '27', '28',
  '31', '32', '33', '34', '35', '37', '38',
  '41', '42', '43', '44', '45', '46', '47', '48', '49',
  '51', '53', '54', '55',
  '61', '62', '63', '64', '65', '66', '67', '68', '69',
  '71', '73', '74', '75', '77', '79',
  '81', '82', '83', '84', '85', '86', '87', '88', '89',
  '91', '92', '93', '94', '95', '96', '97', '98', '99'
]);

const EMAIL_REGEX = /^[^@\s]+@[^@\s]+\.[^@\s]{2,}$/;

export function validateName(name: string): string | undefined {
  const trimmed = name.trim();
  if (!trimmed) return 'O nome é obrigatório.';
  if (trimmed.length < 3) return 'O nome deve possuir pelo menos 3 caracteres.';
  if (trimmed.length > 150) return 'O nome deve possuir no máximo 150 caracteres.';
  return undefined;
}

export function validateEmail(email: string): string | undefined {
  const normalized = email.trim().toLowerCase();
  if (!normalized) return 'O e-mail é obrigatório.';
  if (normalized.length > 254 || !EMAIL_REGEX.test(normalized)) {
    return 'Informe um e-mail válido (ex: nome@dominio.com).';
  }
  return undefined;
}

export function validateBrazilianPhone(phone: string): string | undefined {
  const digits = extractBrazilianPhoneDigits(phone);

  if (!digits) return 'O telefone é obrigatório.';
  if (digits.length !== 10 && digits.length !== 11) {
    return 'Informe um telefone brasileiro válido com DDD (10 ou 11 dígitos).';
  }

  const ddd = digits.slice(0, 2);
  if (!VALID_BRAZILIAN_DDDS.has(ddd)) {
    return `O DDD (${ddd}) não é um código brasileiro válido.`;
  }

  const subscriber = digits.slice(2);
  if (new Set(subscriber).size === 1) {
    return 'O telefone informado não é válido.';
  }

  if (digits.length === 11) {
    if (subscriber[0] !== '9' || subscriber[1] === '0') {
      return 'Celulares brasileiros devem iniciar com o dígito 9 após o DDD.';
    }
    return undefined;
  }

  if (subscriber[0] < '2' || subscriber[0] > '5') {
    return 'Telefones fixos brasileiros devem iniciar entre 2 e 5 após o DDD.';
  }

  return undefined;
}

export function validateContactForm(payload: ContactFormPayload): {
  isValid: boolean;
  errors: ContactFormErrors;
} {
  const errors: ContactFormErrors = {};

  const nameError = validateName(payload.name);
  if (nameError) errors.name = nameError;

  const emailError = validateEmail(payload.email);
  if (emailError) errors.email = emailError;

  const phoneError = validateBrazilianPhone(payload.phone);
  if (phoneError) errors.phone = phoneError;

  return {
    isValid: Object.keys(errors).length === 0,
    errors
  };
}

export interface ParsedApiError {
  summary: string;
  detail: string;
  fieldErrors: ContactFormErrors;
  status?: number;
}

export function parseApiError(error: unknown): ParsedApiError {
  if (axios.isAxiosError<ApiProblemDetails>(error)) {
    const status = error.response?.status;
    const data = error.response?.data;

    if (!error.response) {
      return {
        summary: 'Erro de conexão',
        detail: 'Não foi possível conectar à API em http://localhost:5000. Verifique se o backend está em execução.',
        fieldErrors: {
          general: 'Não foi possível conectar ao servidor da API.'
        }
      };
    }

    const fieldErrors: ContactFormErrors = {};
    if (data?.errors) {
      for (const [key, messages] of Object.entries(data.errors)) {
        const firstMessage = messages?.[0];
        if (!firstMessage) continue;

        const normalizedKey = key.toLowerCase();
        if (normalizedKey === 'name') fieldErrors.name = firstMessage;
        else if (normalizedKey === 'email') fieldErrors.email = firstMessage;
        else if (normalizedKey === 'phone') fieldErrors.phone = firstMessage;
      }
    }

    return {
      summary: data?.title || (status === 409 ? 'Conflito de unicidade' : 'Erro na requisição'),
      detail: data?.detail || 'Verifique os dados informados e tente novamente.',
      fieldErrors,
      status
    };
  }

  return {
    summary: 'Erro inesperado',
    detail: 'Ocorreu um erro inesperado ao processar a solicitação.',
    fieldErrors: {}
  };
}
