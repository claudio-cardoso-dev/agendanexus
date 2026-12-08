<script setup lang="ts">
import { computed, reactive, watch } from 'vue';
import Button from 'primevue/button';
import Dialog from 'primevue/dialog';
import InputText from 'primevue/inputtext';
import Message from 'primevue/message';
import ToggleSwitch from 'primevue/toggleswitch';
import type { Contact, ContactFormErrors, ContactFormPayload } from '@/types/contact';
import { applyBrazilianPhoneMask } from '@/utils/phoneMask';
import {
  validateBrazilianPhone,
  validateContactForm,
  validateEmail,
  validateName
} from '@/utils/validators';

interface Props {
  visible: boolean;
  contact: Contact | null;
  saving: boolean;
  serverErrors: ContactFormErrors;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:visible', value: boolean): void;
  (e: 'submit', payload: ContactFormPayload): void;
}>();

const form = reactive<ContactFormPayload>({
  name: '',
  email: '',
  phone: '',
  isActive: true,
  hasWhatsApp: false
});

const touched = reactive({
  name: false,
  email: false,
  phone: false
});

const clientErrors = reactive<ContactFormErrors>({});

const isEditMode = computed(() => props.contact !== null);
const dialogTitle = computed(() => (isEditMode.value ? 'Editar Contato' : 'Novo Contato'));

const displayErrors = computed<ContactFormErrors>(() => ({
  name: clientErrors.name || props.serverErrors.name,
  email: clientErrors.email || props.serverErrors.email,
  phone: clientErrors.phone || props.serverErrors.phone,
  general: props.serverErrors.general
}));

watch(
  () => [props.visible, props.contact] as const,
  ([isVisible, currentContact]) => {
    if (!isVisible) return;

    form.name = currentContact?.name ?? '';
    form.email = currentContact?.email ?? '';
    form.phone = currentContact ? applyBrazilianPhoneMask(currentContact.phone) : '';
    form.isActive = currentContact?.isActive ?? true;
    form.hasWhatsApp = currentContact?.hasWhatsApp ?? false;

    touched.name = false;
    touched.email = false;
    touched.phone = false;

    clientErrors.name = undefined;
    clientErrors.email = undefined;
    clientErrors.phone = undefined;
  },
  { immediate: true }
);

function onNameInput() {
  if (touched.name) {
    clientErrors.name = validateName(form.name);
  }
}

function onNameBlur() {
  touched.name = true;
  clientErrors.name = validateName(form.name);
}

function onEmailInput() {
  if (touched.email) {
    clientErrors.email = validateEmail(form.email);
  }
}

function onEmailBlur() {
  touched.email = true;
  clientErrors.email = validateEmail(form.email);
}

function onPhoneInput(event: Event) {
  const input = event.target as HTMLInputElement;
  form.phone = applyBrazilianPhoneMask(input.value);
  if (touched.phone) {
    clientErrors.phone = validateBrazilianPhone(form.phone);
  }
}

function onPhoneBlur() {
  touched.phone = true;
  clientErrors.phone = validateBrazilianPhone(form.phone);
}

function closeDialog() {
  if (props.saving) return;
  emit('update:visible', false);
}

function handleSubmit() {
  touched.name = true;
  touched.email = true;
  touched.phone = true;

  const { isValid, errors } = validateContactForm(form);
  clientErrors.name = errors.name;
  clientErrors.email = errors.email;
  clientErrors.phone = errors.phone;

  if (!isValid) return;

  emit('submit', {
    name: form.name.trim(),
    email: form.email.trim().toLowerCase(),
    phone: form.phone,
    isActive: form.isActive,
    hasWhatsApp: form.hasWhatsApp
  });
}
</script>

<template>
  <Dialog
    :visible="visible"
    :header="dialogTitle"
    modal
    :draggable="false"
    :closable="!saving"
    :style="{ width: '32rem', maxWidth: '94vw' }"
    @update:visible="(value: boolean) => emit('update:visible', value)"
  >
    <form class="contact-form" novalidate @submit.prevent="handleSubmit">
      <Message v-if="displayErrors.general" severity="error" :closable="false">
        {{ displayErrors.general }}
      </Message>

      <div class="field">
        <label for="contact-name" class="field-label">
          Nome completo <span class="required">*</span>
        </label>
        <InputText
          id="contact-name"
          v-model="form.name"
          placeholder="Ex: Maria Silva"
          maxlength="150"
          autocomplete="name"
          :invalid="Boolean(displayErrors.name)"
          :disabled="saving"
          fluid
          @input="onNameInput"
          @blur="onNameBlur"
        />
        <small v-if="displayErrors.name" class="field-error">
          {{ displayErrors.name }}
        </small>
      </div>

      <div class="field">
        <label for="contact-email" class="field-label">
          E-mail <span class="required">*</span>
        </label>
        <InputText
          id="contact-email"
          v-model="form.email"
          type="email"
          placeholder="Ex: maria.silva@dominio.com"
          maxlength="254"
          autocomplete="email"
          :invalid="Boolean(displayErrors.email)"
          :disabled="saving"
          fluid
          @input="onEmailInput"
          @blur="onEmailBlur"
        />
        <small v-if="displayErrors.email" class="field-error">
          {{ displayErrors.email }}
        </small>
      </div>

      <div class="field">
        <label for="contact-phone" class="field-label">
          Telefone (BR) <span class="required">*</span>
        </label>
        <InputText
          id="contact-phone"
          :model-value="form.phone"
          type="tel"
          inputmode="numeric"
          placeholder="(11) 98765-4321 ou (11) 3456-7890"
          maxlength="15"
          autocomplete="tel"
          :invalid="Boolean(displayErrors.phone)"
          :disabled="saving"
          fluid
          @input="onPhoneInput"
          @blur="onPhoneBlur"
        />
        <small v-if="displayErrors.phone" class="field-error">
          {{ displayErrors.phone }}
        </small>
        <small v-else class="field-hint">
          Aceita celular (11 dígitos) ou fixo (10 dígitos) com DDD brasileiro.
        </small>
      </div>

      <div class="status-switch-row whatsapp-switch-row">
        <div class="status-switch-label">
          <label for="contact-whatsapp" class="field-label whatsapp-label">
            <i class="pi pi-whatsapp whatsapp-field-icon" />
            Este número também é WhatsApp
          </label>
          <span class="field-hint">
            Habilita o botão de atalho para iniciar conversa diretamente pelo WhatsApp.
          </span>
        </div>
        <ToggleSwitch
          v-model="form.hasWhatsApp"
          input-id="contact-whatsapp"
          :disabled="saving"
        />
      </div>

      <div v-if="isEditMode" class="status-switch-row">
        <div class="status-switch-label">
          <label for="contact-active" class="field-label">Contato ativo</label>
          <span class="field-hint">
            Contatos inativos permanecem no histórico e podem ser filtrados na listagem.
          </span>
        </div>
        <ToggleSwitch
          v-model="form.isActive"
          input-id="contact-active"
          :disabled="saving"
        />
      </div>

      <div class="dialog-footer">
        <Button
          type="button"
          label="Cancelar"
          severity="secondary"
          text
          :disabled="saving"
          @click="closeDialog"
        />
        <Button
          type="submit"
          :label="isEditMode ? 'Salvar alterações' : 'Criar contato'"
          :icon="isEditMode ? 'pi pi-check' : 'pi pi-plus'"
          :loading="saving"
        />
      </div>
    </form>
  </Dialog>
</template>

<style scoped>
.contact-form {
  display: flex;
  flex-direction: column;
  gap: 1.15rem;
  padding-top: 0.25rem;
}

.field {
  display: flex;
  flex-direction: column;
  gap: 0.4rem;
}

.field-label {
  font-size: 0.9rem;
  font-weight: 600;
  color: #1e293b;
}

.required {
  color: #ef4444;
}

.field-error {
  color: #dc2626;
  font-size: 0.8rem;
}

.field-hint {
  color: #64748b;
  font-size: 0.8rem;
}

.status-switch-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 0.85rem 1rem;
  border-radius: 10px;
  background: #f8fafc;
  border: 1px solid #e2e8f0;
}

.status-switch-label {
  display: flex;
  flex-direction: column;
  gap: 0.15rem;
}

.whatsapp-switch-row {
  background: #f0fdf4;
  border-color: #bbf7d0;
}

.whatsapp-label {
  display: inline-flex;
  align-items: center;
  gap: 0.45rem;
}

.whatsapp-field-icon {
  color: #16a34a;
  font-size: 1rem;
}

.dialog-footer {
  display: flex;
  justify-content: flex-end;
  gap: 0.625rem;
  padding-top: 0.5rem;
  border-top: 1px solid #f1f5f9;
}
</style>
