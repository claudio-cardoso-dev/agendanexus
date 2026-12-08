import { api } from '@/services/api';
import type {
  Contact,
  ContactQueryParameters,
  CreateContactRequest,
  PagedResult,
  UpdateContactRequest
} from '@/types/contact';

const RESOURCE = '/contacts';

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
  }
};
