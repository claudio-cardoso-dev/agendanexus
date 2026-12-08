<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import ConfirmDialog from 'primevue/confirmdialog';
import Toast from 'primevue/toast';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import ContactModal from '@/components/ContactModal.vue';
import ContactTable, { type StatusFilterValue } from '@/components/ContactTable.vue';
import { contactService } from '@/services/contactService';
import type {
  Contact,
  ContactFormErrors,
  ContactFormPayload,
  ContactSortField,
  ExportFormat
} from '@/types/contact';
import { parseApiError } from '@/utils/validators';

const toast = useToast();
const confirm = useConfirm();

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

onMounted(() => {
  void fetchContacts();
});
</script>

<template>
  <Toast position="top-right" />
  <ConfirmDialog />

  <div class="app-shell">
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

.header-stats {
  display: flex;
  gap: 0.75rem;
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
