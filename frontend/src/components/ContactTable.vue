<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue';
import Button from 'primevue/button';
import Column from 'primevue/column';
import DataTable, { type DataTablePageEvent, type DataTableSortEvent } from 'primevue/datatable';
import IconField from 'primevue/iconfield';
import InputIcon from 'primevue/inputicon';
import InputText from 'primevue/inputtext';
import Menu from 'primevue/menu';
import type { MenuItem } from 'primevue/menuitem';
import SelectButton from 'primevue/selectbutton';
import Tag from 'primevue/tag';
import type { Contact, ContactSortField, ExportFormat } from '@/types/contact';
import { applyBrazilianPhoneMask, buildWhatsAppUrl, formatDateTimePtBr } from '@/utils/phoneMask';

export type StatusFilterValue = 'all' | 'active' | 'inactive';

interface Props {
  contacts: Contact[];
  totalRecords: number;
  loading: boolean;
  pageNumber: number;
  pageSize: number;
  search: string;
  statusFilter: StatusFilterValue;
  sortBy: ContactSortField;
  sortDescending: boolean;
  actionLoadingId: string | null;
  exporting: boolean;
  selectedContacts: Contact[];
  bulkLoading: boolean;
}

const props = defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:search', value: string): void;
  (e: 'update:statusFilter', value: StatusFilterValue): void;
  (e: 'update:selectedContacts', value: Contact[]): void;
  (e: 'page-change', payload: { pageNumber: number; pageSize: number }): void;
  (e: 'sort-change', payload: { sortBy: ContactSortField; sortDescending: boolean }): void;
  (e: 'create'): void;
  (e: 'edit', contact: Contact): void;
  (e: 'toggle-status', contact: Contact): void;
  (e: 'delete', contact: Contact): void;
  (e: 'refresh'): void;
  (e: 'export', format: ExportFormat): void;
  (e: 'bulk-activate', contacts: Contact[]): void;
  (e: 'bulk-deactivate', contacts: Contact[]): void;
  (e: 'bulk-delete', contacts: Contact[]): void;
}>();

const selectedCount = computed(() => props.selectedContacts.length);
const hasInactiveSelected = computed(() => props.selectedContacts.some((c) => !c.isActive));
const hasActiveSelected = computed(() => props.selectedContacts.some((c) => c.isActive));

function onSelectionChange(value: Contact[] | Contact | null) {
  if (Array.isArray(value)) {
    emit('update:selectedContacts', value);
    return;
  }
  emit('update:selectedContacts', value ? [value] : []);
}

function clearSelection() {
  emit('update:selectedContacts', []);
}

const exportMenuRef = ref<InstanceType<typeof Menu> | null>(null);

const exportButtonLabel = computed(() =>
  selectedCount.value > 0 ? `Exportar (${selectedCount.value})` : 'Exportar'
);

const exportMenuItems = computed<MenuItem[]>(() => {
  const suffix =
    selectedCount.value > 0
      ? ` (${selectedCount.value} ${selectedCount.value === 1 ? 'selecionado' : 'selecionados'})`
      : '';

  return [
    {
      label: `Exportar CSV (.csv)${suffix}`,
      icon: 'pi pi-file',
      command: () => emit('export', 'csv')
    },
    {
      label: `Exportar Excel (.xlsx)${suffix}`,
      icon: 'pi pi-file-excel',
      command: () => emit('export', 'excel')
    }
  ];
});

function toggleExportMenu(event: Event) {
  exportMenuRef.value?.toggle(event);
}

const statusOptions: Array<{ label: string; value: StatusFilterValue }> = [
  { label: 'Todos', value: 'all' },
  { label: 'Ativos', value: 'active' },
  { label: 'Inativos', value: 'inactive' }
];

const localSearch = ref(props.search);
let searchDebounceTimer: ReturnType<typeof setTimeout> | null = null;

watch(
  () => props.search,
  (newValue) => {
    if (newValue !== localSearch.value) {
      localSearch.value = newValue;
    }
  }
);

watch(localSearch, (value) => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
  }
  searchDebounceTimer = setTimeout(() => {
    if (value !== props.search) {
      emit('update:search', value);
    }
  }, 350);
});

onBeforeUnmount(() => {
  if (searchDebounceTimer) {
    clearTimeout(searchDebounceTimer);
  }
});

const firstRecordIndex = computed(() => (props.pageNumber - 1) * props.pageSize);
const sortOrder = computed(() => (props.sortDescending ? -1 : 1));

function onStatusChange(value: StatusFilterValue | null) {
  emit('update:statusFilter', value ?? 'all');
}

function clearSearch() {
  localSearch.value = '';
  emit('update:search', '');
}

function onPage(event: DataTablePageEvent) {
  emit('page-change', {
    pageNumber: event.page + 1,
    pageSize: event.rows
  });
}

function onSort(event: DataTableSortEvent) {
  if (typeof event.sortField !== 'string') return;

  const allowedFields: ContactSortField[] = ['name', 'email', 'createdAt', 'updatedAt', 'isActive'];
  const sortField = allowedFields.includes(event.sortField as ContactSortField)
    ? (event.sortField as ContactSortField)
    : 'name';

  emit('sort-change', {
    sortBy: sortField,
    sortDescending: event.sortOrder === -1
  });
}

function getInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return '?';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
}
</script>

<template>
  <section class="table-card">
    <div class="table-toolbar">
      <div class="toolbar-filters">
        <div class="search-wrapper">
          <IconField>
            <InputIcon class="pi pi-search" />
            <InputText
              v-model="localSearch"
              placeholder="Buscar por nome, e-mail ou telefone..."
              class="search-input"
              aria-label="Buscar contatos"
            />
          </IconField>
          <Button
            v-if="localSearch"
            icon="pi pi-times"
            severity="secondary"
            text
            rounded
            size="small"
            class="clear-search-btn"
            aria-label="Limpar busca"
            @click="clearSearch"
          />
        </div>

        <SelectButton
          :model-value="statusFilter"
          :options="statusOptions"
          option-label="label"
          option-value="value"
          :allow-empty="false"
          aria-label="Filtrar por status"
          @update:model-value="onStatusChange"
        />
      </div>

      <div class="toolbar-actions">
        <Button
          icon="pi pi-download"
          :label="exportButtonLabel"
          :severity="selectedCount > 0 ? 'primary' : 'secondary'"
          outlined
          aria-haspopup="true"
          aria-controls="export_contacts_menu"
          :loading="exporting"
          :disabled="loading || totalRecords === 0"
          @click="toggleExportMenu"
        />
        <Menu
          id="export_contacts_menu"
          ref="exportMenuRef"
          :model="exportMenuItems"
          :popup="true"
        />
        <Button
          icon="pi pi-refresh"
          label="Atualizar"
          severity="secondary"
          outlined
          :loading="loading"
          @click="emit('refresh')"
        />
        <Button
          icon="pi pi-plus"
          label="Novo Contato"
          @click="emit('create')"
        />
      </div>
    </div>

    <div v-if="selectedCount > 0" class="bulk-bar">
      <div class="bulk-info">
        <i class="pi pi-check-square bulk-icon" />
        <span>
          <strong>{{ selectedCount }}</strong>
          {{ selectedCount === 1 ? 'contato selecionado' : 'contatos selecionados' }}
        </span>
      </div>

      <div class="bulk-actions">
        <Button
          icon="pi pi-check-circle"
          label="Ativar"
          severity="success"
          size="small"
          outlined
          :loading="bulkLoading"
          :disabled="!hasInactiveSelected"
          @click="emit('bulk-activate', selectedContacts)"
        />
        <Button
          icon="pi pi-ban"
          label="Desativar"
          severity="warn"
          size="small"
          outlined
          :loading="bulkLoading"
          :disabled="!hasActiveSelected"
          @click="emit('bulk-deactivate', selectedContacts)"
        />
        <Button
          icon="pi pi-trash"
          label="Excluir"
          severity="danger"
          size="small"
          :loading="bulkLoading"
          @click="emit('bulk-delete', selectedContacts)"
        />
        <Button
          icon="pi pi-times"
          label="Limpar"
          severity="secondary"
          size="small"
          text
          :disabled="bulkLoading"
          @click="clearSelection"
        />
      </div>
    </div>

    <DataTable
      :value="contacts"
      :selection="selectedContacts"
      lazy
      paginator
      striped-rows
      data-key="id"
      :first="firstRecordIndex"
      :rows="pageSize"
      :total-records="totalRecords"
      :loading="loading"
      :rows-per-page-options="[5, 10, 20, 50]"
      :sort-field="sortBy"
      :sort-order="sortOrder"
      paginator-template="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown CurrentPageReport"
      current-page-report-template="Exibindo {first} a {last} de {totalRecords} contatos"
      responsive-layout="scroll"
      @update:selection="onSelectionChange"
      @page="onPage"
      @sort="onSort"
    >
      <template #empty>
        <div class="empty-state">
          <i class="pi pi-users empty-icon" />
          <h3>Nenhum contato encontrado</h3>
          <p v-if="localSearch || statusFilter !== 'all'">
            Nenhum registro corresponde aos filtros aplicados. Tente ajustar a busca ou o filtro de status.
          </p>
          <p v-else>
            Sua agenda ainda não possui contatos cadastrados. Clique em <strong>Novo Contato</strong> para começar.
          </p>
          <Button
            v-if="!localSearch && statusFilter === 'all'"
            icon="pi pi-plus"
            label="Cadastrar primeiro contato"
            size="small"
            @click="emit('create')"
          />
        </div>
      </template>

      <Column selection-mode="multiple" header-style="width: 2.75rem" />

      <Column field="name" header="Contato" sortable header-style="min-width: 11rem">
        <template #body="{ data }">
          <div class="contact-name-cell">
            <span class="contact-avatar" :class="{ inactive: !data.isActive }">
              {{ getInitials(data.name) }}
            </span>
            <div class="contact-name-meta">
              <span class="contact-name">{{ data.name }}</span>
              <a :href="`mailto:${data.email}`" class="contact-email-mobile">{{ data.email }}</a>
            </div>
          </div>
        </template>
      </Column>

      <Column
        field="email"
        header="E-mail"
        sortable
        class="col-email"
        header-class="col-email"
        header-style="min-width: 12rem"
      >
        <template #body="{ data }">
          <a :href="`mailto:${data.email}`" class="email-link">{{ data.email }}</a>
        </template>
      </Column>

      <Column field="phone" header="Telefone" header-style="min-width: 10.5rem">
        <template #body="{ data }">
          <div class="phone-cell">
            <span class="phone-badge">
              <i class="pi pi-phone phone-icon" />
              {{ applyBrazilianPhoneMask(data.phone) }}
            </span>
            <a
              v-if="data.hasWhatsApp"
              v-tooltip.top="`Conversar com ${data.name} no WhatsApp`"
              :href="buildWhatsAppUrl(data.phone)"
              target="_blank"
              rel="noopener noreferrer"
              class="whatsapp-btn"
              @click.stop
            >
              <i class="pi pi-whatsapp whatsapp-btn-icon" />
              <span>WhatsApp</span>
            </a>
          </div>
        </template>
      </Column>

      <Column field="isActive" header="Status" sortable header-style="width: 6.25rem">
        <template #body="{ data }">
          <Tag
            :value="data.isActive ? 'Ativo' : 'Inativo'"
            :severity="data.isActive ? 'success' : 'secondary'"
            rounded
          />
        </template>
      </Column>

      <Column
        field="createdAt"
        header="Criado em"
        sortable
        class="col-created-at"
        header-class="col-created-at"
        header-style="width: 9.25rem"
      >
        <template #body="{ data }">
          <span class="date-text">{{ formatDateTimePtBr(data.createdAt) }}</span>
        </template>
      </Column>

      <Column
        header="Ações"
        :exportable="false"
        header-style="width: 7.75rem"
        body-style="text-align: right"
      >
        <template #body="{ data }">
          <div class="row-actions">
            <Button
              v-tooltip.top="'Editar contato'"
              icon="pi pi-pencil"
              severity="info"
              text
              rounded
              size="small"
              aria-label="Editar contato"
              :disabled="actionLoadingId === data.id"
              @click="emit('edit', data)"
            />
            <Button
              v-tooltip.top="data.isActive ? 'Desativar contato' : 'Ativar contato'"
              :icon="data.isActive ? 'pi pi-ban' : 'pi pi-check-circle'"
              :severity="data.isActive ? 'warn' : 'success'"
              text
              rounded
              size="small"
              :aria-label="data.isActive ? 'Desativar contato' : 'Ativar contato'"
              :loading="actionLoadingId === data.id"
              @click="emit('toggle-status', data)"
            />
            <Button
              v-tooltip.top="'Excluir contato'"
              icon="pi pi-trash"
              severity="danger"
              text
              rounded
              size="small"
              aria-label="Excluir contato"
              :disabled="actionLoadingId === data.id"
              @click="emit('delete', data)"
            />
          </div>
        </template>
      </Column>
    </DataTable>
  </section>
</template>

<style scoped>
.table-card {
  background: var(--surface-card);
  border: 1px solid var(--surface-border);
  border-radius: 14px;
  box-shadow: 0 8px 24px rgba(15, 23, 42, 0.05);
  overflow: hidden;
}

.table-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 1rem;
  padding: 1.25rem 1.5rem;
  border-bottom: 1px solid var(--surface-border);
  background: #ffffff;
}

.toolbar-filters {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.75rem;
  flex: 1 1 24rem;
}

.search-wrapper {
  position: relative;
  flex: 1 1 18rem;
  max-width: 24rem;
}

.search-input {
  width: 100%;
  padding-right: 2.25rem;
}

.clear-search-btn {
  position: absolute;
  right: 0.25rem;
  top: 50%;
  transform: translateY(-50%);
}

.toolbar-actions {
  display: flex;
  align-items: center;
  gap: 0.625rem;
}

.bulk-bar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  padding: 0.75rem 1.5rem;
  background: #eef2ff;
  border-bottom: 1px solid #c7d2fe;
}

.bulk-info {
  display: inline-flex;
  align-items: center;
  gap: 0.5rem;
  color: #312e81;
  font-size: 0.92rem;
}

.bulk-icon {
  font-size: 1rem;
  color: #4f46e5;
}

.bulk-actions {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  gap: 0.5rem;
}

.contact-name-cell {
  display: flex;
  align-items: center;
  gap: 0.75rem;
}

.contact-avatar {
  width: 2.25rem;
  height: 2.25rem;
  border-radius: 9999px;
  display: inline-flex;
  align-items: center;
  justify-content: center;
  font-size: 0.8rem;
  font-weight: 700;
  color: #ffffff;
  background: linear-gradient(135deg, #4f46e5, #2563eb);
  flex-shrink: 0;
}

.contact-avatar.inactive {
  background: linear-gradient(135deg, #64748b, #94a3b8);
}

.table-card :deep(.p-datatable-thead > tr > th) {
  padding: 0.75rem 0.75rem;
  white-space: nowrap;
}

.table-card :deep(.p-datatable-tbody > tr > td) {
  padding: 0.7rem 0.75rem;
  vertical-align: middle;
}

.contact-name-meta {
  display: flex;
  flex-direction: column;
  min-width: 0;
}

.contact-name {
  font-weight: 600;
  color: #0f172a;
}

.contact-email-mobile {
  display: none;
  font-size: 0.8rem;
  color: #64748b;
  text-decoration: none;
  overflow-wrap: anywhere;
}

.email-link {
  color: #334155;
  text-decoration: none;
  overflow-wrap: anywhere;
}

.email-link:hover {
  color: #2563eb;
  text-decoration: underline;
}

.phone-cell {
  display: inline-flex;
  align-items: center;
  flex-wrap: wrap;
  gap: 0.45rem;
}

.phone-badge {
  display: inline-flex;
  align-items: center;
  gap: 0.35rem;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  color: #1e293b;
}

.phone-icon {
  font-size: 0.8rem;
  color: #64748b;
}

.whatsapp-btn {
  display: inline-flex;
  align-items: center;
  gap: 0.3rem;
  padding: 0.2rem 0.55rem;
  border-radius: 8px;
  border: 1px solid #e2e8f0;
  background: #ffffff;
  color: #0f172a;
  font-size: 0.78rem;
  font-weight: 500;
  white-space: nowrap;
  text-decoration: none;
  box-shadow: 0 1px 2px rgba(15, 23, 42, 0.05);
  transition: background-color 0.15s ease, border-color 0.15s ease, color 0.15s ease, box-shadow 0.15s ease;
}

.whatsapp-btn:hover {
  background: #f0fdf4;
  border-color: #22c55e;
  color: #15803d;
  box-shadow: 0 2px 6px rgba(34, 197, 94, 0.15);
}

.whatsapp-btn-icon {
  font-size: 0.85rem;
  color: #16a34a;
}

.date-text {
  font-size: 0.84rem;
  color: #475569;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
}

.row-actions {
  display: inline-flex;
  align-items: center;
  justify-content: flex-end;
  white-space: nowrap;
  gap: 0.1rem;
}

.empty-state {
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  padding: 3rem 1.5rem;
  color: #64748b;
  gap: 0.5rem;
}

.empty-icon {
  font-size: 2.5rem;
  color: #94a3b8;
  margin-bottom: 0.25rem;
}

.empty-state h3 {
  margin: 0;
  color: #1e293b;
  font-size: 1.1rem;
}

.empty-state p {
  margin: 0 0 0.75rem;
  max-width: 28rem;
  font-size: 0.92rem;
}

@media (max-width: 1080px) {
  .table-card :deep(.col-created-at) {
    display: none;
  }
}

@media (max-width: 900px) {
  .table-card :deep(.col-email) {
    display: none;
  }

  .contact-email-mobile {
    display: inline;
  }
}

@media (max-width: 768px) {
  .table-toolbar {
    padding: 1rem;
  }

  .bulk-bar {
    padding: 0.75rem 1rem;
  }

  .toolbar-actions {
    width: 100%;
    flex-wrap: wrap;
    justify-content: flex-end;
  }

  .table-card :deep(.p-datatable-thead > tr > th),
  .table-card :deep(.p-datatable-tbody > tr > td) {
    padding: 0.6rem 0.5rem;
  }
}
</style>
