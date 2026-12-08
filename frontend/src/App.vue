<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import Button from 'primevue/button';
import ConfirmDialog from 'primevue/confirmdialog';
import Toast from 'primevue/toast';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import AuthView from '@/components/AuthView.vue';
import AuditLogsModal from '@/components/AuditLogsModal.vue';
import ContactModal from '@/components/ContactModal.vue';
import ContactTable, { type StatusFilterValue } from '@/components/ContactTable.vue';
import { authService } from '@/services/authService';
import { authStorage, UNAUTHORIZED_EVENT } from '@/services/authStorage';
import { contactService } from '@/services/contactService';
import type { LoginPayload, RegisterPayload, UserProfile } from '@/types/auth';
import type {
  Contact,
  ContactAuditLog,
  ContactFormErrors,
  ContactFormPayload,
  ContactSortField,
  ExportFormat
} from '@/types/contact';
import { parseApiError } from '@/utils/validators';

const toast = useToast();
const confirm = useConfirm();

const currentUser = ref<UserProfile | null>(authStorage.getUser());
const authLoading = ref(false);
const authError = ref<string | null>(null);
const isAuthenticated = computed(() => currentUser.value !== null);

const contacts = ref<Contact[]>([]);
const totalRecords = ref(0);
const loading = ref(false);
const saving = ref(false);
const exporting = ref(false);
const bulkLoading = ref(false);
const actionLoadingId = ref<string | null>(null);
const selectedContacts = ref<Contact[]>([]);

const pageNumber = ref(1);
const pageSize = ref(10);
const search = ref('');
const statusFilter = ref<StatusFilterValue>('all');
const sortBy = ref<ContactSortField>('name');
const sortDescending = ref(false);

const modalVisible = ref(false);
const selectedContact = ref<Contact | null>(null);
const modalServerErrors = ref<ContactFormErrors>({});

const auditModalVisible = ref(false);
const auditLogs = ref<ContactAuditLog[]>([]);
const auditLoading = ref(false);

const activeInPageCount = computed(() => contacts.value.filter((c) => c.isActive).length);

function resolveIsActiveFilter(filter: StatusFilterValue): boolean | null {
  if (filter === 'active') return true;
  if (filter === 'inactive') return false;
  return null;
}

async function fetchContacts() {
  loading.value = true;
  try {
    const result = await contactService.getPaged({
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      search: search.value,
      isActive: resolveIsActiveFilter(statusFilter.value),
      sortBy: sortBy.value,
      sortDescending: sortDescending.value
    });

    contacts.value = result.items;
    totalRecords.value = result.totalCount;

    // Mantém selecionados apenas contatos ainda presentes na página atual
    const currentIds = new Set(result.items.map((c) => c.id));
    selectedContacts.value = selectedContacts.value.filter((c) => currentIds.has(c.id));
  } catch (error) {
    const parsed = parseApiError(error);
    toast.add({
      severity: 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 5000
    });
  } finally {
    loading.value = false;
  }
}

function handleSearchUpdate(value: string) {
  search.value = value;
  pageNumber.value = 1;
  selectedContacts.value = [];
  void fetchContacts();
}

function handleStatusFilterUpdate(value: StatusFilterValue) {
  statusFilter.value = value;
  pageNumber.value = 1;
  selectedContacts.value = [];
  void fetchContacts();
}

function handlePageChange(payload: { pageNumber: number; pageSize: number }) {
  pageNumber.value = payload.pageNumber;
  pageSize.value = payload.pageSize;
  selectedContacts.value = [];
  void fetchContacts();
}

function handleSortChange(payload: { sortBy: ContactSortField; sortDescending: boolean }) {
  sortBy.value = payload.sortBy;
  sortDescending.value = payload.sortDescending;
  pageNumber.value = 1;
  selectedContacts.value = [];
  void fetchContacts();
}

function openCreateModal() {
  selectedContact.value = null;
  modalServerErrors.value = {};
  modalVisible.value = true;
}

function openEditModal(contact: Contact) {
  selectedContact.value = contact;
  modalServerErrors.value = {};
  modalVisible.value = true;
}

function handleModalVisibility(visible: boolean) {
  modalVisible.value = visible;
  if (!visible) {
    modalServerErrors.value = {};
  }
}

async function handleFormSubmit(payload: ContactFormPayload) {
  saving.value = true;
  modalServerErrors.value = {};

  try {
    if (selectedContact.value) {
      await contactService.update(selectedContact.value.id, {
        name: payload.name,
        email: payload.email,
        phone: payload.phone,
        isActive: payload.isActive,
        hasWhatsApp: payload.hasWhatsApp
      });

      toast.add({
        severity: 'success',
        summary: 'Contato atualizado',
        detail: `${payload.name} foi atualizado com sucesso.`,
        life: 3500
      });
    } else {
      await contactService.create({
        name: payload.name,
        email: payload.email,
        phone: payload.phone,
        hasWhatsApp: payload.hasWhatsApp
      });

      toast.add({
        severity: 'success',
        summary: 'Contato criado',
        detail: `${payload.name} foi adicionado à agenda.`,
        life: 3500
      });
    }

    modalVisible.value = false;
    await fetchContacts();
  } catch (error) {
    const parsed = parseApiError(error);
    modalServerErrors.value = parsed.fieldErrors;

    toast.add({
      severity: parsed.status === 409 ? 'warn' : 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 5000
    });
  } finally {
    saving.value = false;
  }
}

async function handleToggleStatus(contact: Contact) {
  actionLoadingId.value = contact.id;
  try {
    if (contact.isActive) {
      await contactService.deactivate(contact.id);
      toast.add({
        severity: 'info',
        summary: 'Contato desativado',
        detail: `${contact.name} foi marcado como inativo.`,
        life: 3000
      });
    } else {
      await contactService.activate(contact.id);
      toast.add({
        severity: 'success',
        summary: 'Contato ativado',
        detail: `${contact.name} foi reativado com sucesso.`,
        life: 3000
      });
    }

    await fetchContacts();
  } catch (error) {
    const parsed = parseApiError(error);
    toast.add({
      severity: 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 5000
    });
  } finally {
    actionLoadingId.value = null;
  }
}

function handleDeleteContact(contact: Contact) {
  confirm.require({
    header: 'Confirmar exclusão',
    message: `Deseja realmente excluir o contato "${contact.name}"? Esta ação não pode ser desfeita.`,
    icon: 'pi pi-exclamation-triangle',
    rejectProps: {
      label: 'Cancelar',
      severity: 'secondary',
      outlined: true
    },
    acceptProps: {
      label: 'Excluir',
      severity: 'danger'
    },
    accept: async () => {
      actionLoadingId.value = contact.id;
      try {
        await contactService.remove(contact.id);

        toast.add({
          severity: 'success',
          summary: 'Contato excluído',
          detail: `${contact.name} foi removido da agenda.`,
          life: 3500
        });

        if (contacts.value.length === 1 && pageNumber.value > 1) {
          pageNumber.value -= 1;
        }

        await fetchContacts();
      } catch (error) {
        const parsed = parseApiError(error);
        toast.add({
          severity: 'error',
          summary: parsed.summary,
          detail: parsed.detail,
          life: 5000
        });
      } finally {
        actionLoadingId.value = null;
      }
    }
  });
}

async function handleBulkActivate(selected: Contact[]) {
  const ids = selected.filter((c) => !c.isActive).map((c) => c.id);
  if (ids.length === 0) return;

  bulkLoading.value = true;
  try {
    const result = await contactService.bulkActivate(ids);
    selectedContacts.value = [];

    toast.add({
      severity: 'success',
      summary: 'Contatos ativados',
      detail: `${result.affectedCount} ${result.affectedCount === 1 ? 'contato foi ativado' : 'contatos foram ativados'}.`,
      life: 3500
    });

    await fetchContacts();
  } catch (error) {
    const parsed = parseApiError(error);
    toast.add({
      severity: 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 5000
    });
  } finally {
    bulkLoading.value = false;
  }
}

async function handleBulkDeactivate(selected: Contact[]) {
  const ids = selected.filter((c) => c.isActive).map((c) => c.id);
  if (ids.length === 0) return;

  bulkLoading.value = true;
  try {
    const result = await contactService.bulkDeactivate(ids);
    selectedContacts.value = [];

    toast.add({
      severity: 'info',
      summary: 'Contatos desativados',
      detail: `${result.affectedCount} ${result.affectedCount === 1 ? 'contato foi desativado' : 'contatos foram desativados'}.`,
      life: 3500
    });

    await fetchContacts();
  } catch (error) {
    const parsed = parseApiError(error);
    toast.add({
      severity: 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 5000
    });
  } finally {
    bulkLoading.value = false;
  }
}

function handleBulkDelete(selected: Contact[]) {
  if (selected.length === 0) return;

  const count = selected.length;
  const label = count === 1 ? 'o contato selecionado' : `os ${count} contatos selecionados`;

  confirm.require({
    header: 'Confirmar exclusão em lote',
    message: `Deseja realmente excluir ${label}? Esta ação não pode ser desfeita.`,
    icon: 'pi pi-exclamation-triangle',
    rejectProps: {
      label: 'Cancelar',
      severity: 'secondary',
      outlined: true
    },
    acceptProps: {
      label: `Excluir (${count})`,
      severity: 'danger'
    },
    accept: async () => {
      bulkLoading.value = true;
      try {
        const ids = selected.map((c) => c.id);
        const result = await contactService.bulkDelete(ids);
        selectedContacts.value = [];

        toast.add({
          severity: 'success',
          summary: 'Contatos excluídos',
          detail: `${result.affectedCount} ${result.affectedCount === 1 ? 'contato foi removido' : 'contatos foram removidos'} da agenda.`,
          life: 3500
        });

        if (ids.length >= contacts.value.length && pageNumber.value > 1) {
          pageNumber.value -= 1;
        }

        await fetchContacts();
      } catch (error) {
        const parsed = parseApiError(error);
        toast.add({
          severity: 'error',
          summary: parsed.summary,
          detail: parsed.detail,
          life: 5000
        });
      } finally {
        bulkLoading.value = false;
      }
    }
  });
}

async function handleExport(format: ExportFormat) {
  exporting.value = true;
  const selectedIds = selectedContacts.value.map((c) => c.id);

  try {
    const { blob, fileName } = await contactService.exportContacts(format, {
      ids: selectedIds.length > 0 ? selectedIds : undefined,
      search: search.value,
      isActive: resolveIsActiveFilter(statusFilter.value),
      sortBy: sortBy.value,
      sortDescending: sortDescending.value
    });

    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);

    const detail =
      selectedIds.length > 0
        ? `${selectedIds.length} ${selectedIds.length === 1 ? 'contato selecionado exportado' : 'contatos selecionados exportados'} em "${fileName}".`
        : `Arquivo "${fileName}" gerado com sucesso.`;

    toast.add({
      severity: 'success',
      summary: 'Exportação concluída',
      detail,
      life: 3500
    });
  } catch (error) {
    const parsed = parseApiError(error);
    toast.add({
      severity: 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 5000
    });
  } finally {
    exporting.value = false;
  }
}

function resetWorkspaceState() {
  contacts.value = [];
  totalRecords.value = 0;
  selectedContacts.value = [];
  auditLogs.value = [];
  search.value = '';
  statusFilter.value = 'all';
  pageNumber.value = 1;
  modalVisible.value = false;
  auditModalVisible.value = false;
}

function handleSessionExpired() {
  if (!currentUser.value) return;

  currentUser.value = null;
  resetWorkspaceState();

  toast.add({
    severity: 'warn',
    summary: 'Sessão expirada',
    detail: 'Faça login novamente para continuar acessando a agenda.',
    life: 4500
  });
}

async function handleLogin(payload: LoginPayload) {
  authLoading.value = true;
  authError.value = null;
  try {
    const auth = await authService.login(payload);
    authStorage.save(auth);
    resetWorkspaceState();
    currentUser.value = auth.user;

    toast.add({
      severity: 'success',
      summary: `Bem-vindo, ${auth.user.name}!`,
      detail: 'Autenticação realizada com sucesso.',
      life: 3000
    });

    await fetchContacts();
  } catch (error) {
    const parsed = parseApiError(error);
    authError.value = parsed.detail;
  } finally {
    authLoading.value = false;
  }
}

async function handleRegister(payload: RegisterPayload) {
  authLoading.value = true;
  authError.value = null;
  try {
    const auth = await authService.register(payload);
    authStorage.save(auth);
    resetWorkspaceState();
    currentUser.value = auth.user;

    toast.add({
      severity: 'success',
      summary: 'Conta criada',
      detail: `Bem-vindo à Agenda Nexus, ${auth.user.name}!`,
      life: 3500
    });

    await fetchContacts();
  } catch (error) {
    const parsed = parseApiError(error);
    authError.value = parsed.fieldErrors.email || parsed.fieldErrors.name || parsed.detail;
  } finally {
    authLoading.value = false;
  }
}

async function fetchAuditLogs() {
  auditLoading.value = true;
  try {
    auditLogs.value = await contactService.getAuditLogs(30);
  } catch (error) {
    const parsed = parseApiError(error);
    toast.add({
      severity: 'error',
      summary: parsed.summary,
      detail: parsed.detail,
      life: 4000
    });
  } finally {
    auditLoading.value = false;
  }
}

function openAuditModal() {
  auditModalVisible.value = true;
  void fetchAuditLogs();
}

function handleLogout() {
  authStorage.clear();
  currentUser.value = null;
  resetWorkspaceState();

  toast.add({
    severity: 'info',
    summary: 'Sessão encerrada',
    detail: 'Você saiu da sua conta com segurança.',
    life: 3000
  });
}

onMounted(() => {
  window.addEventListener(UNAUTHORIZED_EVENT, handleSessionExpired);
  if (isAuthenticated.value) {
    void fetchContacts();
  }
});

onBeforeUnmount(() => {
  window.removeEventListener(UNAUTHORIZED_EVENT, handleSessionExpired);
});
</script>

<template>
  <Toast position="top-right" />
  <ConfirmDialog />

  <AuthView
    v-if="!isAuthenticated"
    :loading="authLoading"
    :error-message="authError"
    @login="handleLogin"
    @register="handleRegister"
  />

  <div v-else class="app-shell">
    <header class="app-header">
      <div class="header-inner">
        <div class="brand">
          <div class="brand-icon">
            <i class="pi pi-address-book" />
          </div>
          <div>
            <h1 class="brand-title">Agenda Nexus</h1>
            <p class="brand-subtitle">Gerenciamento de Contatos • Vue 3 + PrimeVue + .NET 8</p>
          </div>
        </div>

        <div class="header-right">
          <div class="header-stats">
            <div class="stat-pill">
              <span class="stat-label">Total encontrado</span>
              <strong class="stat-value">{{ totalRecords }}</strong>
            </div>
            <div class="stat-pill">
              <span class="stat-label">Ativos na página</span>
              <strong class="stat-value stat-active">{{ activeInPageCount }}</strong>
            </div>
          </div>

          <div class="user-pill">
            <Button
              v-tooltip.bottom="'Trilha de auditoria (RabbitMQ)'"
              icon="pi pi-history"
              label="Auditoria"
              severity="contrast"
              text
              size="small"
              class="header-action-btn"
              @click="openAuditModal"
            />
            <div class="user-meta">
              <span class="user-name">{{ currentUser?.name }}</span>
              <span class="user-email">{{ currentUser?.email }}</span>
            </div>
            <Button
              v-tooltip.bottom="'Sair da conta'"
              icon="pi pi-sign-out"
              severity="contrast"
              text
              rounded
              size="small"
              class="logout-btn"
              aria-label="Sair da conta"
              @click="handleLogout"
            />
          </div>
        </div>
      </div>
    </header>

    <main class="app-main">
      <ContactTable
        :contacts="contacts"
        :total-records="totalRecords"
        :loading="loading"
        :page-number="pageNumber"
        :page-size="pageSize"
        :search="search"
        :status-filter="statusFilter"
        :sort-by="sortBy"
        :sort-descending="sortDescending"
        :action-loading-id="actionLoadingId"
        :exporting="exporting"
        :selected-contacts="selectedContacts"
        :bulk-loading="bulkLoading"
        @update:search="handleSearchUpdate"
        @update:status-filter="handleStatusFilterUpdate"
        @update:selected-contacts="selectedContacts = $event"
        @page-change="handlePageChange"
        @sort-change="handleSortChange"
        @create="openCreateModal"
        @edit="openEditModal"
        @toggle-status="handleToggleStatus"
        @delete="handleDeleteContact"
        @refresh="fetchContacts"
        @export="handleExport"
        @bulk-activate="handleBulkActivate"
        @bulk-deactivate="handleBulkDeactivate"
        @bulk-delete="handleBulkDelete"
      />
    </main>

    <ContactModal
      :visible="modalVisible"
      :contact="selectedContact"
      :saving="saving"
      :server-errors="modalServerErrors"
      @update:visible="handleModalVisibility"
      @submit="handleFormSubmit"
    />

    <AuditLogsModal
      :visible="auditModalVisible"
      :logs="auditLogs"
      :loading="auditLoading"
      @update:visible="auditModalVisible = $event"
      @refresh="fetchAuditLogs"
    />
  </div>
</template>

<style scoped>
.app-shell {
  min-height: 100vh;
  display: flex;
  flex-direction: column;
}

.app-header {
  background: linear-gradient(135deg, #1e1b4b 0%, #312e81 55%, #1d4ed8 100%);
  color: #ffffff;
  padding: 1.75rem 1.5rem 4.25rem;
}

.header-inner {
  max-width: 1400px;
  margin: 0 auto;
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1.25rem;
}

.brand {
  display: flex;
  align-items: center;
  gap: 1rem;
}

.brand-icon {
  width: 3rem;
  height: 3rem;
  border-radius: 12px;
  background: rgba(255, 255, 255, 0.14);
  border: 1px solid rgba(255, 255, 255, 0.22);
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 1.4rem;
}

.brand-title {
  margin: 0;
  font-size: 1.5rem;
  font-weight: 700;
  letter-spacing: -0.02em;
}

.brand-subtitle {
  margin: 0.2rem 0 0;
  font-size: 0.88rem;
  color: rgba(226, 232, 240, 0.88);
}

.header-right {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.75rem;
}

.header-stats {
  display: flex;
  gap: 0.75rem;
}

.user-pill {
  display: inline-flex;
  align-items: center;
  gap: 0.65rem;
  background: rgba(255, 255, 255, 0.12);
  border: 1px solid rgba(255, 255, 255, 0.22);
  border-radius: 12px;
  padding: 0.5rem 0.75rem 0.5rem 0.9rem;
}

.user-meta {
  display: flex;
  flex-direction: column;
  line-height: 1.25;
}

.user-name {
  font-size: 0.85rem;
  font-weight: 600;
  color: #ffffff;
}

.user-email {
  font-size: 0.74rem;
  color: rgba(226, 232, 240, 0.82);
}

.logout-btn,
.header-action-btn {
  color: #ffffff !important;
}

.stat-pill {
  background: rgba(255, 255, 255, 0.12);
  border: 1px solid rgba(255, 255, 255, 0.2);
  border-radius: 12px;
  padding: 0.6rem 1rem;
  display: flex;
  flex-direction: column;
  min-width: 8.5rem;
}

.stat-label {
  font-size: 0.75rem;
  color: rgba(226, 232, 240, 0.82);
}

.stat-value {
  font-size: 1.35rem;
  font-weight: 700;
  line-height: 1.25;
}

.stat-active {
  color: #86efac;
}

.app-main {
  max-width: 1400px;
  width: 100%;
  margin: -2.75rem auto 2.5rem;
  padding: 0 1.5rem;
  flex: 1;
}

@media (max-width: 640px) {
  .app-header {
    padding: 1.25rem 0.85rem 3.5rem;
  }

  .app-main {
    padding: 0 0.75rem;
  }

  .header-stats {
    width: 100%;
  }

  .stat-pill {
    flex: 1;
  }
}
</style>
