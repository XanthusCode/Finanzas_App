<!-- src/components/expenses/ScanReceiptModal.vue -->
<template>
  <Teleport to="body">
    <div v-if="modelValue" class="overlay" @click.self="cerrar">
      <div class="modal fade-up">
        <p class="modal-title">Revisa los datos del recibo</p>
        <p class="modal-msg">Confirma o corrige antes de guardar.</p>
        <ExpenseForm
          v-if="gastoPreLlenado"
          :gasto="gastoPreLlenado"
          :loading="loading"
          @submit="onSubmit"
          @cancel="cerrar"
        />
        <p v-else class="modal-msg">Cargando…</p>
      </div>
    </div>
  </Teleport>
</template>

<script setup lang="ts">
import { ref, watch } from 'vue'
import ExpenseForm from './ExpenseForm.vue'
import { useFinanceStore } from '@/stores/finance'
import type { Gasto, ReciboExtraido } from '@/types'

const props = defineProps<{ modelValue: boolean; datos: ReciboExtraido | null; loading?: boolean }>()
const emit = defineEmits<{
  'update:modelValue': [value: boolean]
  submit: [gasto: Omit<Gasto, 'id'>]
}>()

const store = useFinanceStore()
const gastoPreLlenado = ref<Gasto>()

async function resolverCategoria(sugerida: string | null | undefined): Promise<string> {
  if (!sugerida) return ''
  const existente = store.categorias.find(c => c.nombre.toLowerCase() === sugerida.toLowerCase())
  if (existente) return existente.nombre

  await store.agregarCategoria({ nombre: sugerida, activa: true })
  return sugerida
}

watch(() => props.datos, async (datos) => {
  if (!datos) { gastoPreLlenado.value = undefined; return }

  const tipo: 'FIJO' | 'VARIABLE' = 'VARIABLE'
  const categoria = await resolverCategoria(datos.categoriaSugerida)

  gastoPreLlenado.value = {
    categoria,
    detalle: datos.descripcion ?? datos.comercio ?? '',
    monto: datos.monto,
    tipo,
    esRecurrente: false,
    fecha: datos.fecha ?? undefined,
    mes: 0,
    anio: 0,
  } as Gasto
}, { immediate: true })

function cerrar() {
  emit('update:modelValue', false)
}

function onSubmit(gasto: Omit<Gasto, 'id'>) {
  emit('submit', gasto)
  cerrar()
}
</script>

<style scoped>
.modal { width: 420px; max-width: 90vw; gap: 0.35rem; }
.modal-msg { margin-bottom: 0.65rem; }
</style>
