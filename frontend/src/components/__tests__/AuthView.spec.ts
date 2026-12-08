import { mount } from '@vue/test-utils';
import { describe, expect, it } from 'vitest';
import AuthView from '@/components/AuthView.vue';
import { createPrimeVueTestOptions } from '@/test/primevueTestHelper';

describe('AuthView.vue', () => {
  it('valida campos obrigatórios antes de emitir login', async () => {
    const wrapper = mount(AuthView, {
      props: { loading: false, errorMessage: null },
      global: createPrimeVueTestOptions()
    });

    await wrapper.find('form').trigger('submit');

    expect(wrapper.emitted('login')).toBeUndefined();
    expect(wrapper.text()).toContain('O e-mail é obrigatório.');
    expect(wrapper.text()).toContain('A senha é obrigatória.');
  });

  it('preenche credenciais demo e emite evento de login', async () => {
    const wrapper = mount(AuthView, {
      props: { loading: false, errorMessage: null },
      global: createPrimeVueTestOptions()
    });

    await wrapper.find('.demo-box button').trigger('click');
    await wrapper.find('form').trigger('submit');

    expect(wrapper.emitted('login')?.[0]?.[0]).toEqual({
      email: 'admin@agendanexus.com',
      password: 'Admin@123'
    });
  });

  it('bloqueia cadastro quando a confirmação de senha não coincide', async () => {
    const wrapper = mount(AuthView, {
      props: { loading: false, errorMessage: null },
      global: createPrimeVueTestOptions()
    });

    const tabs = wrapper.findAll('.auth-tab');
    await tabs[1].trigger('click');

    await wrapper.find('#auth-name').setValue('Maria Silva');
    await wrapper.find('#auth-email').setValue('maria@example.com');
    await wrapper.find('#auth-password').setValue('Senha@123');
    await wrapper.find('#auth-confirm-password').setValue('Outra@123');
    await wrapper.find('form').trigger('submit');

    expect(wrapper.emitted('register')).toBeUndefined();
    expect(wrapper.text()).toContain('As senhas não coincidem.');
  });

  it('alterna para modo de cadastro e emite evento register quando senhas coincidem', async () => {
    const wrapper = mount(AuthView, {
      props: { loading: false, errorMessage: null },
      global: createPrimeVueTestOptions()
    });

    const tabs = wrapper.findAll('.auth-tab');
    await tabs[1].trigger('click');

    await wrapper.find('#auth-name').setValue('Maria Silva');
    await wrapper.find('#auth-email').setValue('Maria@Example.com');
    await wrapper.find('#auth-password').setValue('Senha@123');
    await wrapper.find('#auth-confirm-password').setValue('Senha@123');
    await wrapper.find('form').trigger('submit');

    expect(wrapper.emitted('register')?.[0]?.[0]).toEqual({
      name: 'Maria Silva',
      email: 'maria@example.com',
      password: 'Senha@123'
    });
  });
});
