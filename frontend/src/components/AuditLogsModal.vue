<script setup lang="ts">
import Button from 'primevue/button';
import Column from 'primevue/column';
import DataTable from 'primevue/datatable';
import Dialog from 'primevue/dialog';
import Tag from 'primevue/tag';
import type { ContactAuditLog } from '@/types/contact';
import { applyBrazilianPhoneMask, formatDateTimePtBr } from '@/utils/phoneMask';

interface Props {
  visible: boolean;
  logs: ContactAuditLog[];
  loading: boolean;
}

defineProps<Props>();

const emit = defineEmits<{
  (e: 'update:visible', value: boolean): void;
  (e: 'refresh'): void;
}>();

function getEventBadge(eventType: string): { label: string; severity: 'success' | 'info' | 'warn' | 'danger' | 'secondary' } {
  switch (eventType) {
    case 'ContactCreated':
      return { label: 'Criado', severity: 'success' };
    case 'ContactUpdated':
      return { label: 'Atualizado', severity: 'info' };
    case 'ContactActivated':
      return { label: 'Ativado', severity: 'success' };
    case 'ContactDeactivated':
      return { label: 'Desativado', severity: 'warn' };
    case 'ContactDeleted':
      return { label: 'Excluído', severity: 'danger' };
    default:
      return { label: eventType, severity: 'secondary' };
  }
}
</script>

<template>
  <Dialog
    :visible="visible"
    header="Trilha de Auditoria (RabbitMQ)"
    modal
    :draggable="false"
    :style="{ width: '56rem', maxWidth: '95vw' }"
    @update:visible="(value: boolean) => emit('update:visible', value)"
  >
    <div class="audit-toolbar">
      <p class="audit-description">
        Eventos publicados na exchange <code>agendanexus.contacts</code> e processados de forma assíncrona pelo consumer Worker.
      </p>
      <Button
        icon="pi pi-refresh"
        label="Atualizar"
        severity="secondary"
        size="small"
        outlined
        :loading="loading"
        @click="emit('refresh')"
      />
    </div>

    <DataTable :value="logs" :loading="loading" striped-rows size="small" responsive-layout="scroll">
      <template #empty>
        <div class="audit-empty">
          Nenhum evento de auditoria registrado ainda. Crie, edite ou exclua um contato para ver os eventos do RabbitMQ.
        </div>
      </template>

      <Column field="eventType" header="Evento" style="width: 8rem">
        <template #body="{ data }">
          <Tag
            :value="getEventBadge(data.eventType).label"
            :severity="getEventBadge(data.eventType).severity"
            rounded
          />
        </template>
      </Column>
      <Column field="contactName" header="Contato" />
      <Column field="contactEmail" header="E-mail" />
      <Column field="contactPhone" header="Telefone">
        <template #body="{ data }">
          {{ applyBrazilianPhoneMask(data.contactPhone) }}
        </template>
      </Column>
      <Column field="processedAt" header="Processado em" style="width: 10rem">
        <template #body="{ data }">
          {{ formatDateTimePtBr(data.processedAt) }}
        </template>
      </Column>
    </DataTable>
  </Dialog>
</template>

<style scoped>
.audit-toolbar {
  display: flex;
  flex-wrap: wrap;
  align-items: center;
  justify-content: space-between;
  gap: 0.75rem;
  margin-bottom: 1rem;
}

.audit-description {
  margin: 0;
  font-size: 0.85rem;
  color: #475569;
}

.audit-empty {
  padding: 2rem 1rem;
  text-align: center;
  color: #64748b;
  font-size: 0.9rem;
}
</style>
