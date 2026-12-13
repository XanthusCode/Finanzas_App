<template>
  <Teleport to="body">
    <div v-if="modelValue" class="overlay" @click.self="emit('update:modelValue', false)">
      <div class="modal fade-up">
        <p class="modal-title">{{ title }}</p>
        <p class="modal-msg">{{ message }}</p>
        <div class="modal-actions">
          <button class="btn" @click="emit('update:modelValue', false)">Cancelar</button>
          <button class="btn btn-danger" @click="confirm">{{ confirmText }}</button>
        </div>
      </div>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
// El botón nombra la acción ("Eliminar", "Quitar límite") en vez de un genérico "Confirmar"
withDefaults(defineProps<{ modelValue: boolean; title: string; message: string; confirmText?: string }>(), {
  confirmText: 'Eliminar',
})
const emit = defineEmits<{
  'update:modelValue': [value: boolean]
  confirm: []
}>()

function confirm() {
  emit('confirm')
  emit('update:modelValue', false)
}
</script>

<style scoped>
/* Título y mensaje juntos; las acciones más separadas */
.modal { width: 320px; gap: 0.5rem; }
.modal-msg { margin-bottom: 0.75rem; }
</style>