import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import axios from 'axios'
import { api, perfilService } from '@/services/api'
import { useCopilot } from '@/composables/useCopilot'

interface AuthResponse {
  token: string
  email: string
  nombre: string
  expiresIn: number
}

const TOKEN_KEY = 'finanzas_token'

export const useAuthStore = defineStore('auth', () => {
  const token = ref<string | null>(localStorage.getItem(TOKEN_KEY))

  const isAuthenticated = computed(() => !!token.value)

  function setSession(data: AuthResponse) {
    token.value = data.token
    localStorage.setItem(TOKEN_KEY, data.token)
  }

  function clearSession() {
    token.value = null
    localStorage.removeItem(TOKEN_KEY)
  }

  async function login(email: string, password: string): Promise<string | null> {
    try {
      const { data } = await api.post<AuthResponse>('/auth/login', { email, password })
      setSession(data)
      return null
    } catch (err) {
      if (axios.isAxiosError(err)) return err.response?.data?.message ?? 'Error al iniciar sesión'
      return 'Error al iniciar sesión'
    }
  }

  async function register(nombre: string, email: string, password: string): Promise<string | null> {
    try {
      const { data } = await api.post<AuthResponse>('/auth/register', { nombre, email, password })
      setSession(data)
      return null
    } catch (err) {
      if (axios.isAxiosError(err)) return err.response?.data?.message ?? 'Error al registrarse'
      return 'Error al registrarse'
    }
  }

  async function changePassword(currentPassword: string, newPassword: string): Promise<string | null> {
    try {
      await api.put('/auth/password', { currentPassword, newPassword })
      return null
    } catch (err) {
      if (axios.isAxiosError(err)) return err.response?.data?.message ?? 'Error al cambiar la contraseña'
      return 'Error al cambiar la contraseña'
    }
  }

  function errorMessage(err: unknown, fallback: string): string {
    if (!axios.isAxiosError(err)) return fallback
    if (err.response?.status === 429) return 'Demasiados intentos. Espera un minuto e inténtalo de nuevo.'
    return err.response?.data?.message ?? fallback
  }

  // El backend responde igual exista o no la cuenta (no revela qué correos están registrados)
  async function forgotPassword(email: string): Promise<string | null> {
    try {
      await api.post('/auth/forgot-password', { email })
      return null
    } catch (err) {
      return errorMessage(err, 'No pudimos enviar el correo. Inténtalo de nuevo.')
    }
  }

  async function resetPassword(token: string, newPassword: string): Promise<string | null> {
    try {
      await api.post('/auth/reset-password', { token, newPassword })
      return null
    } catch (err) {
      return errorMessage(err, 'No pudimos cambiar la contraseña. Inténtalo de nuevo.')
    }
  }

  async function updateNombre(nombre: string): Promise<string | null> {
    try {
      const { data } = await perfilService.updateNombre(nombre)
      setSession(data)
      return null
    } catch (err) {
      if (axios.isAxiosError(err)) return err.response?.data?.message ?? 'Error al actualizar el perfil'
      return 'Error al actualizar el perfil'
    }
  }

  function logout() {
    clearSession()
    useCopilot().limpiar()
  }

  return { token, isAuthenticated, login, register, changePassword, forgotPassword, resetPassword, updateNombre, logout }
})
