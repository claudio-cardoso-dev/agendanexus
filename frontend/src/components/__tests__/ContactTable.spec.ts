import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import ContactTable from '@/components/ContactTable.vue';
import { createPrimeVueTestOptions } from '@/test/primevueTestHelper';
import type { Contact } from '@/types/contact';

const contactsFixture: Contact[] = [
  {
    id: '11111111-1111-1111-1111-111111111111',
    name: 'Maria Silva',
    email: 'maria@example.com',
    phone: '11987654321',
    createdAt: '2026-12-07T12:00:00Z',
    updatedAt: null,
    isActive: true,
    hasWhatsApp: true
  },
  {
    id: '22222222-2222-2222-2222-222222222222',
    name: 'João Pereira',
    email: 'joao@example.com',
    phone: '2134567890',
    createdAt: '2026-12-07T13:00:00Z',
    updatedAt: null,
    isActive: false,
    hasWhatsApp: false
  }
];

function mountTable(overrides: Record<string, unknown> = {}) {
  return mount(ContactTable, {
    props: {
      contacts: contactsFixture,
      totalRecords: contactsFixture.length,
      loading: false,
      pageNumber: 1,
      pageSize: 10,
      search: '',
      statusFilter: 'all' as const,
      sortBy: 'name' as const,
      sortDescending: false,
      actionLoadingId: null,
      exporting: false,
      selectedContacts: [] as Contact[],
      bulkLoading: false,
      ...overrides
    },
    global: createPrimeVueTestOptions()
  });
}

describe('ContactTable.vue', () => {
  it('renderiza contatos, telefone formatado e botão WhatsApp apenas quando habilitado', () => {
    const wrapper = mountTable();

    expect(wrapper.text()).toContain('Maria Silva');
    expect(wrapper.text()).toContain('(11) 98765-4321');
    expect(wrapper.text()).toContain('João Pereira');
    expect(wrapper.text()).toContain('(21) 3456-7890');

    const whatsAppLinks = wrapper.findAll('a.whatsapp-btn');
    expect(whatsAppLinks).toHaveLength(1);
    expect(whatsAppLinks[0].attributes('href')).toBe('https://wa.me/5511987654321');
  });

  it('exibe barra de ações em lote e contagem no botão Exportar quando há contatos selecionados', async () => {
    const wrapper = mountTable({
      selectedContacts: contactsFixture
    });

    expect(wrapper.find('.bulk-bar').exists()).toBe(true);
    expect(wrapper.text()).toContain('2 contatos selecionados');
    expect(wrapper.text()).toContain('Exportar (2)');

    const bulkButtons = wrapper.findAll('.bulk-actions button');
    await bulkButtons[0].trigger('click'); // Ativar
    await bulkButtons[1].trigger('click'); // Desativar
    await bulkButtons[2].trigger('click'); // Excluir

    expect(wrapper.emitted('bulk-activate')).toHaveLength(1);
    expect(wrapper.emitted('bulk-deactivate')).toHaveLength(1);
    expect(wrapper.emitted('bulk-delete')).toHaveLength(1);
  });

  it('emite eventos de editar, alternar status e excluir nas ações de linha', async () => {
    const wrapper = mountTable();

    await wrapper.find('button[aria-label="Editar contato"]').trigger('click');
    await wrapper.find('button[aria-label="Desativar contato"]').trigger('click');
    await wrapper.find('button[aria-label="Excluir contato"]').trigger('click');

    expect(wrapper.emitted('edit')?.[0]?.[0]).toEqual(contactsFixture[0]);
    expect(wrapper.emitted('toggle-status')?.[0]?.[0]).toEqual(contactsFixture[0]);
    expect(wrapper.emitted('delete')?.[0]?.[0]).toEqual(contactsFixture[0]);
  });

  it('exibe estado vazio amigável quando não há contatos', () => {
    const wrapper = mountTable({ contacts: [], totalRecords: 0 });

    expect(wrapper.text()).toContain('Nenhum contato encontrado');
  });
});
