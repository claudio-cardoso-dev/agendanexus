import { createApp } from 'vue';
import PrimeVue from 'primevue/config';
import ConfirmationService from 'primevue/confirmationservice';
import ToastService from 'primevue/toastservice';
import Tooltip from 'primevue/tooltip';
import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';
import 'primeicons/primeicons.css';
import '@/style.css';
import App from '@/App.vue';

const AgendaNexusPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '{indigo.50}',
      100: '{indigo.100}',
      200: '{indigo.200}',
      300: '{indigo.300}',
      400: '{indigo.400}',
      500: '{indigo.500}',
      600: '{indigo.600}',
      700: '{indigo.700}',
      800: '{indigo.800}',
      900: '{indigo.900}',
      950: '{indigo.950}'
    }
  }
});

const app = createApp(App);

app.use(PrimeVue, {
  theme: {
    preset: AgendaNexusPreset,
    options: {
      darkModeSelector: false
    }
  },
  locale: {
    accept: 'Sim',
    reject: 'Não',
    emptyMessage: 'Nenhum registro encontrado',
    emptyFilterMessage: 'Nenhum resultado encontrado'
  }
});

app.use(ToastService);
app.use(ConfirmationService);
app.directive('tooltip', Tooltip);

app.mount('#app');
