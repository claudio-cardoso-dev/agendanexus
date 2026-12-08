import { api } from '@/services/api';
import type {
  BulkOperationResponse,
  Contact,
  ContactAuditLog,
  ContactExportParameters,
  ContactQueryParameters,
  CreateContactRequest,
  ExportFormat,
  PagedResult,
  UpdateContactRequest
} from '@/types/contact';

const RESOURCE = '/contacts';

function extractFileNameFromHeader(
  contentDisposition: string | undefined,
  fallbackFileName: string
): string {
  if (!contentDisposition) return fallbackFileName;

  const utf8Match = contentDisposition.match(/filename\*=UTF-8''([^;\n]+)/i);
  if (utf8Match?.[1]) {
    return decodeURIComponent(utf8Match[1].replace(/["']/g, ''));
  }

  const asciiMatch = contentDisposition.match(/filename=([^;\n]+)/i);
  if (asciiMatch?.[1]) {
    return asciiMatch[1].trim().replace(/["']/g, '');
  }

  return fallbackFileName;
}

export const contactService = {
  async getPaged(params: ContactQueryParameters): Promise<PagedResult<Contact>> {
    const query: Record<string, string | number | boolean> = {
      pageNumber: params.pageNumber,
      pageSize: params.pageSize
    };

    if (params.search && params.search.trim().length > 0) {
      query.search = params.search.trim();
    }

    if (params.isActive !== undefined && params.isActive !== null) {
      query.isActive = params.isActive;
    }

    if (params.sortBy) {
      query.sortBy = params.sortBy;
    }

    if (params.sortDescending !== undefined) {
      query.sortDescending = params.sortDescending;
    }

    const { data } = await api.get<PagedResult<Contact>>(RESOURCE, { params: query });
    return data;
  },

  async getById(id: string): Promise<Contact> {
    const { data } = await api.get<Contact>(`${RESOURCE}/${id}`);
    return data;
  },

  async create(payload: CreateContactRequest): Promise<Contact> {
    const { data } = await api.post<Contact>(RESOURCE, payload);
    return data;
  },

  async update(id: string, payload: UpdateContactRequest): Promise<Contact> {
    const { data } = await api.put<Contact>(`${RESOURCE}/${id}`, payload);
    return data;
  },

  async activate(id: string): Promise<void> {
    await api.patch(`${RESOURCE}/${id}/activate`);
  },

  async deactivate(id: string): Promise<void> {
    await api.patch(`${RESOURCE}/${id}/deactivate`);
  },

  async remove(id: string): Promise<void> {
    await api.delete(`${RESOURCE}/${id}`);
  },

  async bulkActivate(ids: string[]): Promise<BulkOperationResponse> {
    const { data } = await api.patch<BulkOperationResponse>(`${RESOURCE}/bulk/activate`, { ids });
    return data;
  },

  async bulkDeactivate(ids: string[]): Promise<BulkOperationResponse> {
    const { data } = await api.patch<BulkOperationResponse>(`${RESOURCE}/bulk/deactivate`, { ids });
    return data;
  },

  async bulkDelete(ids: string[]): Promise<BulkOperationResponse> {
    const { data } = await api.post<BulkOperationResponse>(`${RESOURCE}/bulk/delete`, { ids });
    return data;
  },

  async getAuditLogs(limit = 30): Promise<ContactAuditLog[]> {
    const { data } = await api.get<ContactAuditLog[]>(`${RESOURCE}/audit`, { params: { limit } });
    return data;
  },

  async exportContacts(
    format: ExportFormat,
    params: ContactExportParameters
  ): Promise<{ blob: Blob; fileName: string }> {
    const searchParams = new URLSearchParams();

    if (params.ids && params.ids.length > 0) {
      for (const id of params.ids) {
        searchParams.append('ids', id);
      }
    } else {
      if (params.search && params.search.trim().length > 0) {
        searchParams.append('search', params.search.trim());
      }

      if (params.isActive !== undefined && params.isActive !== null) {
        searchParams.append('isActive', String(params.isActive));
      }
    }

    if (params.sortBy) {
      searchParams.append('sortBy', params.sortBy);
    }

    if (params.sortDescending !== undefined) {
      searchParams.append('sortDescending', String(params.sortDescending));
    }

    const endpoint = format === 'csv' ? `${RESOURCE}/export/csv` : `${RESOURCE}/export/excel`;
    const fallbackFileName = format === 'csv' ? 'contatos.csv' : 'contatos.xlsx';

    const response = await api.get<Blob>(endpoint, {
      params: searchParams,
      responseType: 'blob'
    });

    const contentDisposition = response.headers['content-disposition'] as string | undefined;
    const fileName = extractFileNameFromHeader(contentDisposition, fallbackFileName);

    return {
      blob: response.data,
      fileName
    };
  }
};
