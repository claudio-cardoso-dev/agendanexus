export interface Contact {
  id: string;
  name: string;
  email: string;
  phone: string;
  createdAt: string;
  updatedAt: string | null;
  isActive: boolean;
  hasWhatsApp: boolean;
}

export interface CreateContactRequest {
  name: string;
  email: string;
  phone: string;
  hasWhatsApp: boolean;
}

export interface UpdateContactRequest {
  name: string;
  email: string;
  phone: string;
  isActive: boolean;
  hasWhatsApp: boolean;
}

export interface PagedResult<T> {
  items: T[];
  pageNumber: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasPreviousPage: boolean;
  hasNextPage: boolean;
}

export type ContactSortField = 'name' | 'email' | 'createdAt' | 'updatedAt' | 'isActive';

export interface ContactQueryParameters {
  pageNumber: number;
  pageSize: number;
  search?: string;
  isActive?: boolean | null;
  sortBy?: ContactSortField;
  sortDescending?: boolean;
}

export interface ApiProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export interface ContactFormErrors {
  name?: string;
  email?: string;
  phone?: string;
  general?: string;
}

export interface ContactFormPayload {
  name: string;
  email: string;
  phone: string;
  isActive: boolean;
  hasWhatsApp: boolean;
}

export type ExportFormat = 'csv' | 'excel';

export interface ContactExportParameters {
  search?: string;
  isActive?: boolean | null;
  sortBy?: ContactSortField;
  sortDescending?: boolean;
  ids?: string[];
}

export interface BulkOperationResponse {
  affectedCount: number;
}

export interface ContactAuditLog {
  id: string;
  contactId: string;
  eventType: string;
  contactName: string;
  contactEmail: string;
  contactPhone: string;
  occurredAt: string;
  processedAt: string;
}
