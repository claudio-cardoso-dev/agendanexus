/**
 * Extrai apenas os dígitos de um telefone brasileiro, removendo o DDI +55 quando presente.
 */
export function extractBrazilianPhoneDigits(value: string): string {
  let digits = value.replace(/\D/g, '');

  if ((digits.length === 12 || digits.length === 13) && digits.startsWith('55')) {
    digits = digits.slice(2);
  }

  return digits.slice(0, 11);
}

/**
 * Aplica máscara dinâmica de telefone brasileiro:
 * - Fixo (10 dígitos): (11) 3456-7890
 * - Celular (11 dígitos): (11) 98765-4321
 */
export function applyBrazilianPhoneMask(value: string): string {
  const digits = extractBrazilianPhoneDigits(value);

  if (digits.length === 0) return '';
  if (digits.length <= 2) return `(${digits}`;
  if (digits.length <= 6) return `(${digits.slice(0, 2)}) ${digits.slice(2)}`;
  if (digits.length <= 10) {
    return `(${digits.slice(0, 2)}) ${digits.slice(2, 6)}-${digits.slice(6)}`;
  }

  return `(${digits.slice(0, 2)}) ${digits.slice(2, 7)}-${digits.slice(7, 11)}`;
}

/**
 * Monta o link direto de conversa no WhatsApp (wa.me com DDI 55).
 */
export function buildWhatsAppUrl(phone: string): string {
  const digits = extractBrazilianPhoneDigits(phone);
  return `https://wa.me/55${digits}`;
}

/**
 * Formata datas ISO-8601 no padrão brasileiro (dd/MM/yyyy HH:mm).
 */
export function formatDateTimePtBr(isoDate: string | null): string {
  if (!isoDate) return '—';

  const date = new Date(isoDate);
  if (Number.isNaN(date.getTime())) return '—';

  return new Intl.DateTimeFormat('pt-BR', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  }).format(date);
}
