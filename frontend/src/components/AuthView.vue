<script setup lang="ts">
import { reactive, ref } from 'vue';
import Button from 'primevue/button';
import InputText from 'primevue/inputtext';
import Message from 'primevue/message';
import type { LoginPayload, RegisterPayload } from '@/types/auth';
import { validateEmail, validateName } from '@/utils/validators';

interface Props {
  loading: boolean;
  errorMessage: string | null;
}

defineProps<Props>();

const emit = defineEmits<{
  (e: 'login', payload: LoginPayload): void;
  (e: 'register', payload: RegisterPayload): void;
}>();

const mode = ref<'login' | 'register'>('login');

const form = reactive({
  name: '',
  email: '',
  password: '',
  confirmPassword: ''
});

const errors = reactive<{ name?: string; email?: string; password?: string; confirmPassword?: string }>({});

function switchMode(nextMode: 'login' | 'register') {
  mode.value = nextMode;
  form.confirmPassword = '';
  errors.name = undefined;
  errors.email = undefined;
  errors.password = undefined;
  errors.confirmPassword = undefined;
}

function fillDemoCredentials() {
  mode.value = 'login';
  form.email = 'admin@agendanexus.com';
  form.password = 'Admin@123';
  form.confirmPassword = '';
  errors.email = undefined;
  errors.password = undefined;
  errors.confirmPassword = undefined;
}

function validate(): boolean {
  errors.name = mode.value === 'register' ? validateName(form.name) : undefined;
  errors.email = validateEmail(form.email);

  if (!form.password) {
    errors.password = 'A senha é obrigatória.';
  } else if (mode.value === 'register' && form.password.length < 6) {
    errors.password = 'A senha deve possuir pelo menos 6 caracteres.';
  } else {
    errors.password = undefined;
  }

  if (mode.value === 'register') {
    if (!form.confirmPassword) {
      errors.confirmPassword = 'A confirmação de senha é obrigatória.';
    } else if (form.confirmPassword !== form.password) {
      errors.confirmPassword = 'As senhas não coincidem.';
    } else {
      errors.confirmPassword = undefined;
    }
  } else {
    errors.confirmPassword = undefined;
  }

  return !errors.name && !errors.email && !errors.password && !errors.confirmPassword;
}

function handleSubmit() {
  if (!validate()) return;

  if (mode.value === 'login') {
    emit('login', {
      email: form.email.trim().toLowerCase(),
      password: form.password
    });
  } else {
    emit('register', {
      name: form.name.trim(),
      email: form.email.trim().toLowerCase(),
      password: form.password
    });
  }
}
</script>

<template>
  <div class="auth-page">
    <div class="auth-card">
      <div class="auth-brand">
        <div class="auth-logo">
          <i class="pi pi-address-book" />
        </div>
        <h1>Agenda Nexus</h1>
        <p>Acesse sua agenda protegida por autenticação JWT</p>
      </div>

      <div class="auth-tabs" role="tablist">
        <button
          type="button"
          class="auth-tab"
          :class="{ active: mode === 'login' }"
          @click="switchMode('login')"
        >
          Entrar
        </button>
        <button
          type="button"
          class="auth-tab"
          :class="{ active: mode === 'register' }"
          @click="switchMode('register')"
        >
          Criar conta
        </button>
      </div>

      <form class="auth-form" novalidate @submit.prevent="handleSubmit">
        <Message v-if="errorMessage" severity="error" :closable="false">
          {{ errorMessage }}
        </Message>

        <div v-if="mode === 'register'" class="field">
          <label for="auth-name" class="field-label">Nome completo</label>
          <InputText
            id="auth-name"
            v-model="form.name"
            placeholder="Ex: Maria Silva"
            autocomplete="name"
            :invalid="Boolean(errors.name)"
            :disabled="loading"
            fluid
          />
          <small v-if="errors.name" class="field-error">{{ errors.name }}</small>
        </div>

        <div class="field">
          <label for="auth-email" class="field-label">E-mail</label>
          <InputText
            id="auth-email"
            v-model="form.email"
            type="email"
            placeholder="nome@dominio.com"
            autocomplete="email"
            :invalid="Boolean(errors.email)"
            :disabled="loading"
            fluid
          />
          <small v-if="errors.email" class="field-error">{{ errors.email }}</small>
        </div>

        <div class="field">
          <label for="auth-password" class="field-label">Senha</label>
          <InputText
            id="auth-password"
            v-model="form.password"
            type="password"
            :placeholder="mode === 'register' ? 'Mínimo 6 caracteres' : 'Sua senha'"
            :autocomplete="mode === 'register' ? 'new-password' : 'current-password'"
            :invalid="Boolean(errors.password)"
            :disabled="loading"
            fluid
          />
          <small v-if="errors.password" class="field-error">{{ errors.password }}</small>
        </div>

        <div v-if="mode === 'register'" class="field">
          <label for="auth-confirm-password" class="field-label">Confirmar senha</label>
          <InputText
            id="auth-confirm-password"
            v-model="form.confirmPassword"
            type="password"
            placeholder="Repita a senha"
            autocomplete="new-password"
            :invalid="Boolean(errors.confirmPassword)"
            :disabled="loading"
            fluid
          />
          <small v-if="errors.confirmPassword" class="field-error">{{ errors.confirmPassword }}</small>
        </div>

        <Button
          type="submit"
          :label="mode === 'login' ? 'Entrar na Agenda' : 'Criar conta e entrar'"
          :icon="mode === 'login' ? 'pi pi-sign-in' : 'pi pi-user-plus'"
          :loading="loading"
          fluid
        />

        <div v-if="mode === 'login'" class="demo-box">
          <div class="demo-text">
            <strong>Conta de demonstração:</strong>
            <span>admin@agendanexus.com / Admin@123</span>
          </div>
          <Button
            type="button"
            label="Preencher"
            severity="secondary"
            size="small"
            outlined
            :disabled="loading"
            @click="fillDemoCredentials"
          />
        </div>
      </form>
    </div>
  </div>
</template>

<style scoped>
.auth-page {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 1.5rem;
  background: linear-gradient(135deg, #1e1b4b 0%, #312e81 55%, #1d4ed8 100%);
}

.auth-card {
  width: 100%;
  max-width: 26.5rem;
  background: #ffffff;
  border-radius: 16px;
  padding: 2rem;
  box-shadow: 0 24px 50px rgba(15, 23, 42, 0.28);
}

.auth-brand {
  text-align: center;
  margin-bottom: 1.5rem;
}

.auth-logo {
  width: 3.25rem;
  height: 3.25rem;
  margin: 0 auto 0.75rem;
  border-radius: 12px;
  background: linear-gradient(135deg, #4f46e5, #2563eb);
  color: #ffffff;
  display: flex;
  align-items: center;
  justify-content: center;
  font-size: 1.5rem;
}

.auth-brand h1 {
  margin: 0;
  font-size: 1.45rem;
  color: #0f172a;
}

.auth-brand p {
  margin: 0.35rem 0 0;
  font-size: 0.88rem;
  color: #64748b;
}

.auth-tabs {
  display: grid;
  grid-template-columns: 1fr 1fr;
  background: #f1f5f9;
  padding: 0.25rem;
  border-radius: 10px;
  margin-bottom: 1.25rem;
}

.auth-tab {
  border: none;
  background: transparent;
  padding: 0.55rem;
  border-radius: 8px;
  font-weight: 600;
  font-size: 0.9rem;
  color: #475569;
  cursor: pointer;
  transition: background-color 0.15s ease, color 0.15s ease;
}

.auth-tab.active {
  background: #ffffff;
  color: #312e81;
  box-shadow: 0 1px 4px rgba(15, 23, 42, 0.08);
}

.auth-form {
  display: flex;
  flex-direction: column;
  gap: 1rem;
}

.field {
  display: flex;
  flex-direction: column;
  gap: 0.35rem;
}

.field-label {
  font-size: 0.88rem;
  font-weight: 600;
  color: #1e293b;
}

.field-error {
  color: #dc2626;
  font-size: 0.8rem;
}

.demo-box {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.75rem 0.9rem;
  border-radius: 10px;
  background: #f8fafc;
  border: 1px dashed #cbd5e1;
  margin-top: 0.25rem;
}

.demo-text {
  display: flex;
  flex-direction: column;
  font-size: 0.78rem;
  color: #475569;
}

.demo-text strong {
  color: #1e293b;
}
</style>
