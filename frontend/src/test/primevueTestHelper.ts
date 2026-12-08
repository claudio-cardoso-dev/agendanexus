import PrimeVue from 'primevue/config';
import Tooltip from 'primevue/tooltip';

export function createPrimeVueTestOptions() {
  return {
    plugins: [[PrimeVue, { unstyled: true }]] as [typeof PrimeVue, Record<string, unknown>][],
    directives: {
      tooltip: Tooltip
    },
    stubs: {
      teleport: true,
      Dialog: {
        props: ['visible', 'header'],
        template: '<div v-if="visible" class="dialog-stub"><slot /></div>'
      }
    }
  };
}
