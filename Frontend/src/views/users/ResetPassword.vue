<template>
  <div class="auth-page">
    <div class="auth-shell auth-shell--single">
      <section class="glass">
        <div class="glass-logo"><AppLogo /></div>

        <!-- Enlace sin token -->
        <div v-if="!token" class="auth-done" role="alert">
          <span class="auth-done-icon auth-done-icon--error"><Link2Off :size="22" :stroke-width="1.9" /></span>
          <h1 class="auth-title">Enlace no válido</h1>
          <p class="auth-subtitle">Este enlace está incompleto. Pide uno nuevo y ábrelo directamente desde el correo.</p>
          <RouterLink to="/forgot-password" class="btn-submit btn-link">
            Pedir un enlace nuevo <ArrowRight :size="16" :stroke-width="2.2" class="btn-arrow" />
          </RouterLink>
        </div>

        <!-- Contraseña cambiada -->
        <div v-else-if="listo" class="auth-done" role="status">
          <span class="auth-done-icon"><CircleCheck :size="22" :stroke-width="1.9" /></span>
          <h1 class="auth-title">Contraseña actualizada</h1>
          <p class="auth-subtitle">Ya puedes iniciar sesión con tu nueva contraseña.</p>
          <RouterLink to="/login" class="btn-submit btn-link">
            Iniciar sesión <ArrowRight :size="16" :stroke-width="2.2" class="btn-arrow" />
          </RouterLink>
        </div>

        <!-- Formulario -->
        <template v-else>
          <h1 class="auth-title">Crea una contraseña nueva</h1>
          <p class="auth-subtitle">Elige una que no hayas usado antes.</p>

          <form class="auth-form" novalidate @submit.prevent="onSubmit">
            <div class="field">
              <label class="field-label" for="reset-password">Nueva contraseña</label>
              <div class="input-wrap" :class="{ 'has-error': errors.password }">
                <LockKeyhole :size="16" :stroke-width="1.9" class="input-icon" />
                <input
                  id="reset-password"
                  v-model="form.password"
                  :type="showPassword ? 'text' : 'password'"
                  class="field-input"
                  placeholder="Crea una contraseña segura"
                  autocomplete="new-password"
                  autofocus
                  aria-describedby="reset-pw-strength"
                  :aria-invalid="!!errors.password"
                  @focus="passwordFocused = true"
                  @blur="passwordFocused = false"
                />
                <button
                  type="button"
                  class="eye-btn"
                  :aria-label="showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'"
                  @click="showPassword = !showPassword"
                >
                  <EyeOff v-if="showPassword" :size="16" :stroke-width="1.9" />
                  <Eye v-else :size="16" :stroke-width="1.9" />
                </button>
              </div>

              <div id="reset-pw-strength" class="pw-strength" :class="`pw-strength--${fuerza.nivel}`" aria-live="polite">
                <div class="pw-bars">
                  <span v-for="n in passwordRequirements.length" :key="n" :class="{ 'is-on': n <= cumplidos }" />
                </div>
                <span class="pw-label">{{ form.password ? fuerza.texto : 'Mín. 8 caracteres, mayúscula, minúscula y número' }}</span>
              </div>

              <Transition name="pw-reqs">
                <ul v-if="passwordFocused && cumplidos < passwordRequirements.length" class="pw-requirements">
                  <li v-for="req in passwordRequirements" :key="req.id" :class="{ met: req.test(form.password) }">
                    <Check v-if="req.test(form.password)" :size="12" :stroke-width="3" />
                    <Circle v-else :size="12" :stroke-width="2.4" />
                    {{ req.label }}
                  </li>
                </ul>
              </Transition>
              <span v-if="errors.password" class="field-error">{{ errors.password }}</span>
            </div>

            <div class="field">
              <label class="field-label" for="reset-confirm">Confirma la contraseña</label>
              <div class="input-wrap" :class="{ 'has-error': errors.confirm }">
                <LockKeyhole :size="16" :stroke-width="1.9" class="input-icon" />
                <input
                  id="reset-confirm"
                  v-model="form.confirm"
                  :type="showPassword ? 'text' : 'password'"
                  class="field-input"
                  placeholder="Repítela"
                  autocomplete="new-password"
                  :aria-invalid="!!errors.confirm"
                />
              </div>
              <span v-if="errors.confirm" class="field-error">{{ errors.confirm }}</span>
            </div>

            <p v-if="serverError" class="server-error" role="alert">
              <CircleAlert :size="15" :stroke-width="2" /> {{ serverError }}
              <RouterLink v-if="enlaceVencido" to="/forgot-password" class="auth-link">Pedir otro</RouterLink>
            </p>

            <button type="submit" class="btn-submit" :disabled="loading">
              <span v-if="loading" class="spinner" />
              {{ loading ? 'Guardando…' : 'Guardar contraseña' }}
              <ArrowRight v-if="!loading" :size="16" :stroke-width="2.2" class="btn-arrow" />
            </button>
          </form>
        </template>

        <p v-if="!listo" class="auth-footer">
          <RouterLink to="/login" class="auth-link auth-back">
            <ArrowLeft :size="14" :stroke-width="2.2" /> Volver a iniciar sesión
          </RouterLink>
        </p>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, reactive, computed } from 'vue'
import { useRoute, RouterLink } from 'vue-router'
import {
  LockKeyhole, Eye, EyeOff, ArrowRight, ArrowLeft, CircleAlert, CircleCheck, Check, Circle, Link2Off,
} from '@lucide/vue'
import { z } from 'zod'
import { useAuthStore } from '@/stores/auth'
import { passwordRequirements, passwordSchema } from '@/schemas'
import AppLogo from '@/components/common/AppLogo.vue'
import '@/assets/styles/auth.css'

const route = useRoute()
const auth = useAuthStore()

const token = computed(() => (typeof route.query.token === 'string' ? route.query.token.trim() : ''))

const form = reactive({ password: '', confirm: '' })
const errors = reactive({ password: '', confirm: '' })
const serverError = ref('')
const enlaceVencido = ref(false)
const loading = ref(false)
const listo = ref(false)
const showPassword = ref(false)
const passwordFocused = ref(false)

// Mismos requisitos y barra de fuerza que el registro
const cumplidos = computed(() => passwordRequirements.filter(r => r.test(form.password)).length)
const fuerza = computed(() => {
  const n = cumplidos.value
  const total = passwordRequirements.length
  if (!form.password) return { nivel: 'vacia', texto: '' }
  if (n === total)    return { nivel: 'fuerte', texto: 'Contraseña segura' }
  if (n >= total - 1) return { nivel: 'media', texto: 'Casi lista' }
  return { nivel: 'debil', texto: 'Contraseña débil' }
})

const schema = z.object({ password: passwordSchema, confirm: z.string() })
  .refine(d => d.password === d.confirm, { message: 'Las contraseñas no coinciden', path: ['confirm'] })

async function onSubmit() {
  errors.password = ''
  errors.confirm = ''
  serverError.value = ''
  enlaceVencido.value = false

  const result = schema.safeParse(form)
  if (!result.success) {
    result.error.issues.forEach(i => {
      const f = i.path[0] as keyof typeof errors
      if (f in errors && !errors[f]) errors[f] = i.message
    })
    return
  }

  loading.value = true
  const err = await auth.resetPassword(token.value, form.password)
  loading.value = false

  if (err) {
    serverError.value = err
    enlaceVencido.value = err.includes('venció')
    return
  }
  listo.value = true
}
</script>
