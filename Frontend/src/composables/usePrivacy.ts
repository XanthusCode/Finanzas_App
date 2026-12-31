import { ref, watch } from 'vue'

// 1. La clave con la que se guarda en el navegador
const PRIVACY_KEY = 'finanzas_privacy'

// 2. El estado global: UNA sola copia para toda la app
export const privado = ref(localStorage.getItem(PRIVACY_KEY) === '1')

// 3. Guardar cada vez que cambie
watch(privado, valor => {
  localStorage.setItem(PRIVACY_KEY, valor ? '1' : '0')
})

// 4. Lo que usan los componentes (el botón del Navbar)
export function usePrivacy() {
  function toggle() {
    privado.value = !privado.value
  }
  return { privado, toggle }
}