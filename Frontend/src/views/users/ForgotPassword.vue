<template>
  <div class="auth-page">
    <div class="auth-shell auth-shell--single">
      <section class="glass">
        <div class="glass-logo"><AppLogo /></div>

        <!-- Paso 2: correo enviado -->
        <div v-if="enviado" class="auth-done" role="status">
          <span class="auth-done-icon"><MailCheck :size="22" :stroke-width="1.9" /></span>
          <h1 class="auth-title">Revisa tu correo</h1>
          <p class="auth-subtitle">
            Si <strong>{{ form.email }}</strong> tiene una cuenta, te enviamos un enlace para crear una
            contraseña nueva. Vence en 1 hora.
          </p>
          <p class="auth-hint">¿No llega? Revisa la carpeta de spam o
            <button type="button" class="auth-link auth-link--btn" :disabled="loading" @click="onSubmit">
              {{ loading ? 'reenviando…' : 'envíalo otra vez' }}
            </button>.
          </p>
        </div>

        <!-- Paso 1: pedir el correo -->
        <template v-else>
          <h1 class="auth-title">¿Olvidaste tu contraseña?</h1>
          <p class="auth-subtitle">Escribe tu correo y te enviamos un enlace para crear una nueva.</p>

          <form class="auth-form" novalidate @submit.prevent="onSubmit">
            <div class="field">
              <label class="field-label" for="forgot-email">Correo electrónico</label>
              <div class="input-wrap" :class="{ 'has-error': errors.email }">
                <Mail :size="16" :stroke-width="1.9" class="input-icon" />
                <input
                  id="forgot-email"
                  v-model="form.email"
                  type="email"
                  class="field-input"
                  placeholder="tu@correo.com"
                  autocomplete="email"
                  autofocus
                  :aria-invalid="!!errors.email"
                />
              </div>
              <span v-if="errors.email" class="field-error">{{ errors.email }}</span>
            </div>

            <p v-if="serverError" class="server-error" role="alert">
              <CircleAlert :size="15" :stroke-width="2" /> {{ serverError }}
            </p>

            <button type="submit" class="btn-submit" :disabled="loading">
              <span v-if="loading" class="spinner" />
              {{ loading ? 'Enviando…' : 'Enviar enlace' }}
              <ArrowRight v-if="!loading" :size="16" :stroke-width="2.2" class="btn-arrow" />
            </button>
          </form>
        </template>

        <p class="auth-footer">
          <RouterLink to="/login" class="auth-link auth-back">
            <ArrowLeft :size="14" :stroke-width="2.2" /> Volver a iniciar sesión
          </RouterLink>
        </p>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive } from 'vue'
import { RouterLink } from 'vue-router'
import { Mail, MailCheck, ArrowRight, ArrowLeft, CircleAlert } from '@lucide/vue'
import { z } from 'zod'
import { useAuthStore } from '@/stores/auth'
import AppLogo from '@/components/common/AppLogo.vue'
import '@/assets/styles/auth.css'

const auth = useAuthStore()

const form = reactive({ email: '' })
const errors = reactive({ email: '' })
const serverError = ref('')
const loading = ref(false)
const enviado = ref(false)

const schema = z.object({ email: z.email({ message: 'Correo inválido' }) })

async function onSubmit() {
  errors.email = ''
  serverError.value = ''

  const result = schema.safeParse(form)
  if (!result.success) {
    errors.email = result.error.issues[0]?.message ?? 'Correo inválido'
    return
  }

  loading.value = true
  const err = await auth.forgotPassword(form.email.trim())
  loading.value = false

  if (err) { serverError.value = err; return }
  enviado.value = true
}
</script>
