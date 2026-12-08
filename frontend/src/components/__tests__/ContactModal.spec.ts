import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import ContactModal from '@/components/ContactModal.vue';
import { createPrimeVueTestOptions } from '@/test/primevueTestHelper';
import type { Contact } from '@/types/contact';

const sampleContact: Contact = {
  id: '11111111-1111-1111-1111-111111111111',
  name: 'Maria Silva',
  email: 'maria@example.com',
  phone: '11987654321',
  createdAt: '2026-12-07T12:00:00Z',
  updatedAt: null,
  isActive: true,
  hasWhatsApp: true
};

describe('ContactModal.vue', () => {
  it('exibe erros de validação e não emite submit quando formulário está inválido', async () => {
    const wrapper = mount(ContactModal, {
      props: {
        visible: true,
        contact: null,
        saving: false,
        serverErrors: {}
      },
      global: createPrimeVueTestOptions()
    });

    await wrapper.find('form').trigger('submit');

    expect(wrapper.emitted('submit')).toBeUndefined();
    expect(wrapper.text()).toContain('O nome é obrigatório.');
    expect(wrapper.text()).toContain('O e-mail é obrigatório.');
    expect(wrapper.text()).toContain('O telefone é obrigatório.');
  });

  it('aplica máscara de telefone BR e emite submit com dados normalizados', async () => {
    const wrapper = mount(ContactModal, {
      props: {
        visible: true,
        contact: null,
        saving: false,
        serverErrors: {}
      },
      global: createPrimeVueTestOptions()
    });

    await wrapper.find('#contact-name').setValue('  João Pedro  ');
    await wrapper.find('#contact-email').setValue('JOAO@Example.com');

    const phoneInput = wrapper.find('#contact-phone');
    await phoneInput.setValue('11987654321');
    await phoneInput.trigger('input');

    await wrapper.find('#contact-whatsapp').setValue(true);
    await wrapper.find('form').trigger('submit');

    const emitted = wrapper.emitted('submit');
    expect(emitted).toHaveLength(1);
    expect(emitted?.[0]?.[0]).toEqual({
      name: 'João Pedro',
      email: 'joao@example.com',
      phone: '(11) 98765-4321',
      isActive: true,
      hasWhatsApp: true
    });
  });

  it('preenche campos existentes no modo edição e exibe erros do servidor', () => {
    const wrapper = mount(ContactModal, {
      props: {
        visible: true,
        contact: sampleContact,
        saving: false,
        serverErrors: {
          email: 'Já existe outro contato cadastrado com este e-mail.'
        }
      },
      global: createPrimeVueTestOptions()
    });

    expect((wrapper.find('#contact-name').element as HTMLInputElement).value).toBe('Maria Silva');
    expect((wrapper.find('#contact-phone').element as HTMLInputElement).value).toBe('(11) 98765-4321');
    expect(wrapper.find('#contact-active').exists()).toBe(true);
    expect(wrapper.text()).toContain('Já existe outro contato cadastrado com este e-mail.');
  });
});
