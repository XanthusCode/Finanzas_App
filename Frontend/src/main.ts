import { createApp } from 'vue'
import { createPinia } from 'pinia'
import router from './router'
import App from './App.vue'
// Estilos globales, uno por tema (los .vue solo tienen lo propio del módulo).
// Se importan aquí y no con @import en CSS: en dev, Vite no resolvía los @import.
import './assets/styles/tokens.css'
import './assets/styles/base.css'
import './assets/styles/components.css'
import './assets/styles/forms.css'
import './assets/styles/modals.css'
import './assets/styles/states.css'
import './assets/styles/layout.css'
import './assets/styles/transitions.css'

const app = createApp(App)
app.use(createPinia())
app.use(router)
app.mount('#app')