<template>
  <div class="fade-up">
    <div class="page-header">
      <div>
        <div class="section-label">Finanzas</div>
        <h1 class="page-title">Cuentas</h1>
      </div>
      <div class="header-actions">
        <button v-if="cuentas.length >= 2" class="btn btn-new-account" @click="abrirTransferencia()">
          <ArrowLeftRight :size="15" :stroke-width="2.4" />
          Transferir
        </button>
        <button class="btn btn-primary btn-new-account" @click="abrirForm()">
          <Plus :size="15" :stroke-width="2.4" />
          Nueva cuenta
        </button>
      </div>
    </div>

    <!-- Hero: total en cuentas a todo el ancho -->
    <div v-if="!loading && cuentas.length > 0" class="hero">
      <div class="hero-main">
        <span class="hero-label">Total en cuentas</span>
        <span class="hero-val" :class="{ 'is-neg': totalGeneral < 0 }">{{ fmt(totalGeneral) }}</span>
        <span class="hero-sub">en {{ cuentas.length }} cuenta{{ cuentas.length !== 1 ? 's' : '' }}</span>
      </div>

      <div v-if="distribucion.length > 0" class="hero-dist">
        <div class="dist-bar">
          <span
            v-for="d in distribucion"
            :key="d.id"
            class="dist-seg"
            :style="{ width: d.pct + '%', background: d.color }"
            :title="`${d.nombre}: ${d.pct}%`"
          />
        </div>
        <ul class="dist-legend">
          <li v-for="d in distribucion" :key="d.id">
            <span class="dist-dot" :style="{ background: d.color }" />
            <span class="dist-name">{{ d.nombre }}</span>
            <span class="dist-pct">{{ d.pct }}%</span>
          </li>
        </ul>
      </div>
    </div>

    <div v-if="loading" class="loading-list">
      <div v-for="i in 3" :key="i" class="skeleton-row" />
    </div>

    <template v-else-if="cuentas.length > 0">
      <div class="cuentas-grid">
        <article v-for="c in cuentas" :key="c.id" class="cuenta-card" :style="{ '--tc': TIPO_META[c.tipo].color }">
          <div class="cuenta-top">
            <div class="cuenta-tipo">
              <span class="cuenta-icon"><component :is="TIPO_META[c.tipo].icon" :size="17" :stroke-width="1.9" /></span>
              <span class="tipo-badge">{{ TIPO_LABEL[c.tipo] }}</span>
            </div>
            <div class="cuenta-actions">
              <button class="icon-btn" title="Editar" aria-label="Editar cuenta" @click="abrirForm(c)">
                <Pencil :size="14" :stroke-width="1.9" />
              </button>
              <button class="icon-btn icon-btn--danger" title="Eliminar" aria-label="Eliminar cuenta" @click="eliminar(c)">
                <Trash2 :size="14" :stroke-width="1.9" />
              </button>
            </div>
          </div>

          <div class="cuenta-body">
            <p class="cuenta-nombre">{{ c.nombre }}</p>
            <p class="cuenta-saldo" :class="{ 'is-neg': c.saldo < 0 }">{{ fmt(c.saldo) }}</p>
            <p v-if="totalGeneral > 0 && c.saldo > 0" class="cuenta-share">{{ Math.round(c.saldo / totalGeneral * 100) }}% de tu dinero</p>
          </div>

          <button class="btn-mov" @click="abrirMovimientoModal(c)">
            <Plus :size="14" :stroke-width="2.4" />
            Nuevo movimiento
          </button>
        </article>
      </div>
    </template>

    <template v-else>
      <div class="empty-state">
        <span class="empty-icon"><Landmark :size="24" :stroke-width="1.8" /></span>
        <p class="empty-state-title">Sin cuentas registradas</p>
        <p class="empty-state-sub">Crea tu efectivo, cuentas bancarias o alcancía para saber cuánto tienes en cada una</p>
        <button class="btn btn-primary" style="margin-top: 0.75rem" @click="abrirForm()">
          <Plus :size="15" :stroke-width="2.4" /> Nueva cuenta
        </button>
      </div>
    </template>

    <!-- Modal de crear una cuenta -->
     <Teleport to="body"> 
        <div v-if="formVisible" class="overlay" @click.self="cerrarForm">
        <div class="modal">
          <p class="modal-title">{{ editando ? 'Editar cuenta' : 'Nueva cuenta' }}</p>

          <div class="field-group">
            <div class="label-row">
              <label class="field-label">Nombre</label>
              <span class="char-counter" :class="{ 'char-counter--limit': form.nombre.length >= 100 }">{{ form.nombre.length }}/100</span>
            </div>
            <input v-model="form.nombre" class="input" maxlength="100" placeholder="ej. Bancolombia, Efectivo, Alcancía viaje" />
          </div>

          <div class="field-group">
            <label class="field-label">Tipo</label>
            <div class="select-wrap">
              <select v-model="form.tipo" class="input">
                <option v-for="(label, tipo) in TIPO_LABEL" :key="tipo" :value="tipo">{{ label }}</option>
              </select>
            </div>
          </div>

          <div v-if="!editando" class="field-group">
            <label class="field-label">Saldo inicial (opcional)</label>
            <CurrencyInput v-model="form.saldoInicial" class="input" />
          </div>

          <div class="modal-actions">
            <button class="btn" @click="cerrarForm">Cancelar</button>
            <button class="btn btn-primary" :disabled="!form.nombre.trim() || guardando" @click="guardar">
              {{ guardando ? '…' : 'Guardar' }}
            </button>
          </div>
        </div>
        </div>
    </Teleport> 

    <!-- Modal de registrar un movimiento -->
    <Teleport to="body"> 
      <div v-if="movModalVisible" class="modal-backdrop" @click.self="cerrarMovimientoModal">
      <div class="modal">
        <p class="modal-title">Registrar movimiento</p>

        <div class="field-group">
          <label class="field-label">Tipo</label>
          <div class="tipo-toggle">
            <button class="tipo-btn" :class="{ active: movTipo === 'DEPOSITO' }" @click="movTipo = 'DEPOSITO'">Depósito</button>
            <button class="tipo-btn" :class="{ active: movTipo === 'RETIRO' }" @click="movTipo = 'RETIRO'">Retiro</button>
          </div>
        </div>

        <div class="field-group">
          <label class="field-label">Monto</label>
          <CurrencyInput v-model="movMonto" class="input" />
        </div>

        <div class="field-group">
          <label class="field-label">Descripción (opcional)</label>
          <input v-model="movDescripcion" class="input" placeholder="ej. Ahorro del mes" />
        </div>

        <!-- Mientras carga no se sabe si hay movimientos: se ve el círculo.
             Al terminar, la sección solo queda si la cuenta tiene al menos uno. -->
        <div v-if="loadingMovimientos || historialConSaldo.length > 0" class="mov-historial">
          <!-- Cargando: círculo girando centrado en el espacio de la lista -->
          <div v-if="loadingMovimientos" class="mov-loading" role="status" aria-live="polite">
            <span class="mov-spinner" aria-hidden="true" />
            <span>Cargando movimientos…</span>
          </div>

          <div v-else>
            <div  class="mov-historial-head">
            <span class="field-label">Movimientos de la cuenta</span>
            <span v-if="movCuenta" class="mov-saldo-actual" :class="movCuenta.saldo >= 0 ? 'total-pos' : 'total-neg'">
              Saldo: {{ fmt(movCuenta.saldo) }}
            </span>
          </div>
          <p class="mov-hint">Incluye ingresos y gastos que asignaste a esta cuenta. Saldo = suma de todo.</p>
          <div class="mov-historial-list">
            <div v-for="(m, i) in historialConSaldo" :key="i" class="mov-historial-row">
              <span class="mov-row-main">
                <span class="mov-tag" :class="`mov-tag--${m.tipo.toLowerCase()}`">{{ LINEA_LABEL[m.tipo] }}</span>
                {{ fmtFecha(m.fecha) }}<span v-if="m.descripcion"> · {{ m.descripcion }}</span>
              </span>
              <span class="mov-row-nums">
                <span :class="m.monto >= 0 ? 'total-pos' : 'total-neg'">{{ m.monto >= 0 ? '+' : '' }}{{ fmt(m.monto) }}</span>
                <span class="mov-row-saldo">{{ fmt(m.saldoTras) }}</span>
              </span>
              <!-- Hueco fijo en todas las filas: así los montos quedan alineados haya botón o no -->
              <span class="mov-row-action">
                <button v-if="m.tipo === 'MOVIMIENTO' && !m.deudaId" class="icon-btn icon-btn--danger" title="Eliminar" aria-label="Eliminar movimiento" @click="pedirBorrarMovimiento(m)">
                  <Trash2 :size="14" :stroke-width="1.9" />
                </button>
              </span>
            </div>
          </div>
          </div>
        </div>

        <div class="modal-actions">
          <button class="btn" @click="cerrarMovimientoModal">Cancelar</button>
          <button class="btn btn-primary" :disabled="movMonto <= 0 || movGuardando" @click="guardarMovimiento">
            {{ movGuardando ? '…' : 'Guardar' }}
          </button>
        </div>
      </div>
      </div>
    </Teleport>

    <!-- Modal de transferencia -->
    <Teleport to="body"> 
        <div v-if="transferVisible" class="overlay" @click.self="cerrarTransferencia">
        <div class="modal">
          <p class="modal-title"> Transferir entre cuentas </p>

          <div class="field-group">
            <label class="field-label">Desde </label>
            <div class="select-wrap">
             <select v-model="transferOrigenId" class="input">
                <option :value="null" disabled>Elige una cuenta</option>
                <option v-for="c in cuentas" :key="c.id" :value="c.id">
                  {{ c.nombre }} · {{ fmt(c.saldo) }}
                </option>
              </select>
            </div>
          </div>

          <div class="field-group">
            <label class="field-label">Hacia</label>
            <div class="select-wrap">
              <select v-model="transferDestinoId" class="input">
                <option :value="null" disabled>Elige una cuenta</option>
                <option v-for="c in cuentasDestino" :key="c.id" :value="c.id">
                  {{ c.nombre }} · {{ fmt(c.saldo) }}
                </option>
              </select>
            </div>
          </div>

          <div class="field-group">
            <label class="field-label"> Monto </label>
            <CurrencyInput v-model="transferMonto" class="input" />
          </div>

          <div class="field-group">
            <label class="field-label">Descripción (opcional)</label>
            <input v-model="transferDescripcion" maxlength="150" class="input" placeholder="ej. Para el arriendo" />
          </div>

          <div class="modal-actions">
            <button class="btn" @click="cerrarTransferencia">Cancelar</button>
            <button class="btn btn-primary" :disabled="!transferOrigenId || !transferDestinoId || transferMonto <= 0 || transferGuardando" @click="guardarTransferencia()">
              {{ transferGuardando ? '…' : 'Transferir' }}
            </button>
          </div>
        </div>
        </div>
    </Teleport> 
   
    <ConfirmModal
      v-model="showConfirm"
      title="Eliminar cuenta"
      message="Se eliminará la cuenta y dejará de contarse en tu total. Esta acción no se puede deshacer."
      @confirm="confirmDelete"
    />

    <ConfirmModal
      v-model="showConfirmMov"
      title="Eliminar movimiento"
      :message="mensajeBorrarMov"
      @confirm="confirmarBorrarMovimiento"
    />
  </div>
</template>

<script setup lang="ts">
import { ref, computed, reactive, onMounted, type Component, watch } from 'vue'
import {
  Plus, Pencil, Trash2, Landmark, PiggyBank, Wallet, Smartphone, CreditCard, Bitcoin, CircleDollarSign, ArrowLeftRight
} from '@lucide/vue'
import type { Cuenta, LineaCuenta, TipoCuenta } from '@/types'
import { cuentasService } from '@/services/api'
import { fmtCOP as fmt } from '@/utils'
import { useToast } from '@/composables/useToast'
import CurrencyInput from '@/components/common/CurrencyInput.vue'
import ConfirmModal from '@/components/common/ConfirmModal.vue'

const toast = useToast()

const TIPO_LABEL: Record<TipoCuenta, string> = {
  EFECTIVO: 'Efectivo',
  BANCO: 'Banco',
  BILLETERA_DIGITAL: 'Billetera digital',
  TARJETA_CREDITO: 'Tarjeta de crédito',
  ALCANCIA: 'Alcancía',
  CRIPTO: 'Cripto',
  OTRO: 'Otro',
}

// Ícono + color (hex para poder usarlo también en la barra de distribución)
const TIPO_META: Record<TipoCuenta, { icon: Component; color: string }> = {
  EFECTIVO:          { icon: Wallet,           color: '#10b981' },
  BANCO:             { icon: Landmark,         color: '#60a5fa' },
  BILLETERA_DIGITAL: { icon: Smartphone,       color: '#a78bfa' },
  TARJETA_CREDITO:   { icon: CreditCard,       color: '#fb923c' },
  ALCANCIA:          { icon: PiggyBank,        color: '#f472b6' },
  CRIPTO:            { icon: Bitcoin,          color: '#facc15' },
  OTRO:              { icon: CircleDollarSign, color: '#94a3b8' },
}

// Reparto del dinero entre cuentas con saldo positivo
const distribucion = computed(() => {
  const positivas = cuentas.value.filter(c => c.saldo > 0)
  const total = positivas.reduce((s, c) => s + c.saldo, 0)
  if (total <= 0) return []
  return positivas
    .sort((a, b) => b.saldo - a.saldo)
    .map((c, i) => ({ id: c.id, nombre: c.nombre, color: DIST_COLORS[i % DIST_COLORS.length], pct: Math.round(c.saldo / total * 100) }))
})
const DIST_COLORS = ['#60a5fa', '#10b981', '#a78bfa', '#fb923c', '#f472b6', '#facc15']

const LINEA_LABEL: Record<LineaCuenta['tipo'], string> = {
  MOVIMIENTO: 'Manual',
  INGRESO: 'Ingreso',
  GASTO: 'Gasto',
}

const cuentas = ref<Cuenta[]>([])
const loading = ref(false)
const loadingMovimientos = ref(false)
const guardando = ref(false)
const formVisible = ref(false)
const editando = ref<Cuenta | null>(null)
const showConfirm = ref(false)
const pendingId = ref<string | null>(null)

const showConfirmMov = ref(false)
const movPendiente = ref<LineaCuenta | null>(null)

const mensajeBorrarMov = computed(() => 
  movPendiente.value?.transferenciaId
    ? 'Este movimiento es parte de una transferencia: también se borrará en la otra cuenta y ambos saldos volverán a como estaban'
    : 'Se quitará del historial y el saldo de la cuenta cambiará. Esta acción no se puede deshacer.') 

const form = reactive({
  nombre: '',
  tipo: 'EFECTIVO' as TipoCuenta,
  saldoInicial: 0,
})

const totalGeneral = computed(() => cuentas.value.reduce((s, c) => s + c.saldo, 0))

function fmtFecha(f: string) {
  return new Date(f).toLocaleDateString('es-CO', { day: 'numeric', month: 'short', year: 'numeric' })
}

async function cargar() {
  loading.value = true
  try {
    const { data } = await cuentasService.getAll()
    cuentas.value = data
  } finally {
    loading.value = false
  }
}

function abrirForm(c?: Cuenta) {
  editando.value = c ?? null
  form.nombre = c?.nombre ?? ''
  form.tipo = c?.tipo ?? 'EFECTIVO'
  form.saldoInicial = 0
  formVisible.value = true
}

function cerrarForm() { formVisible.value = false }

async function guardar() {
  guardando.value = true
  try {
    if (editando.value?.id) {
      const { data } = await cuentasService.update(editando.value.id, { nombre: form.nombre.trim(), tipo: form.tipo })
      const idx = cuentas.value.findIndex(c => c.id === data.id)
      if (idx !== -1) cuentas.value[idx] = data
      toast.success('Cuenta actualizada')
    } else {
      const { data } = await cuentasService.create({ nombre: form.nombre.trim(), tipo: form.tipo, saldoInicial: form.saldoInicial })
      cuentas.value.push(data)
      toast.success('Cuenta creada')
    }
    cerrarForm()
  } catch {
    toast.error('No se pudo guardar la cuenta')
  } finally {
    guardando.value = false
  }
}

function eliminar(c: Cuenta) {
  pendingId.value = c.id ?? null
  showConfirm.value = true
}

function pedirBorrarMovimiento(m: LineaCuenta) {
  movPendiente.value = m
  showConfirmMov.value = true
}

async function confirmDelete() {
  if (!pendingId.value) return
  try {
    await cuentasService.delete(pendingId.value)
    cuentas.value = cuentas.value.filter(c => c.id !== pendingId.value)
    toast.success('Cuenta eliminada')
  } catch {
    toast.error('No se pudo eliminar la cuenta')
  } finally {
    pendingId.value = null
  }
}

async function confirmarBorrarMovimiento() {
  if (!movPendiente.value) return
  const linea = movPendiente.value
  try {
    await cuentasService.deleteMovimiento(linea.id)
    movHistorial.value = movHistorial.value.filter(m => m.id !== linea.id)
    await cargar()
    movCuenta.value = cuentas.value.find(c => c.id === movCuentaId.value) ?? null
    toast.success('Movimiento eliminado')
  } catch (err: any) {
    toast.error(err?.response?.data?.message || 'No se pudo eliminar el movimiento')
  } finally {
    movPendiente.value = null
  }
}

// Movimientos
const movModalVisible = ref(false)
const movCuentaId = ref<string | null>(null)
const movCuenta = ref<Cuenta | null>(null)
const movTipo = ref<'DEPOSITO' | 'RETIRO'>('DEPOSITO')
const movMonto = ref(0)
const movDescripcion = ref('')
const movGuardando = ref(false)
const movHistorial = ref<LineaCuenta[]>([])
const transferVisible = ref(false)
const transferOrigenId = ref<string | null>(null)
const transferDestinoId = ref<string | null>(null)
const transferMonto = ref(0)
const transferDescripcion = ref('')
const transferGuardando = ref(false)

const cuentasDestino = computed(() => {
  if (!transferOrigenId.value) return cuentas.value
  return cuentas.value.filter(c => c.id !== transferOrigenId.value)
})

// Saldo corriente por línea: el historial viene del más nuevo al más viejo,
// así que el saldo tras la línea i = saldo actual − suma de las líneas más nuevas.
const historialConSaldo = computed(() => {
  const saldo = movCuenta.value?.saldo ?? 0
  let acum = 0
  return movHistorial.value.map(m => {
    const saldoTras = saldo - acum
    acum += m.monto
    return { ...m, saldoTras }
  })
})

const abrirTransferencia = () => {
  transferVisible.value = true
  transferOrigenId.value = null
  transferDestinoId.value = null
  transferMonto.value = 0
  transferDescripcion.value = ''
}

const cerrarTransferencia = () => {
  transferVisible.value = false
  transferOrigenId.value = null
  transferDestinoId.value = null
  transferMonto.value = 0
  transferDescripcion.value = ''
}

async function guardarTransferencia() {
  if (!transferOrigenId.value || !transferDestinoId.value || transferMonto.value <= 0) return
  transferGuardando.value = true
  try {
    await cuentasService.transferir(transferOrigenId.value, transferDestinoId.value, transferMonto.value, transferDescripcion.value.trim() || undefined)
    cerrarTransferencia()
    await cargar()
    toast.success('Transferencia registrada')
  } catch (err: any) {
    toast.error(err?.response?.data?.message || 'No se pudo registrar la transferencia')
  } finally {
    transferGuardando.value = false
  }
}

async function abrirMovimientoModal(c: Cuenta) {
  movCuentaId.value = c.id!
  movCuenta.value = c
  movTipo.value = 'DEPOSITO'
  movMonto.value = 0
  movDescripcion.value = ''
  movHistorial.value = []
  movModalVisible.value = true
  // Cuenta sin movimientos: no hay nada que cargar, así que ni círculo ni petición.
  // Solo se salta con un false explícito, por si el backend aún no manda el campo.
  if (c.tieneMovimientos === false) return
  loadingMovimientos.value = true
  try {
    // El círculo se queda al menos 400 ms: en local la respuesta llega tan rápido que
    // si no, solo parpadea. Si la petición tarda más, no agrega espera.
    const [{ data }] = await Promise.all([
      cuentasService.getMovimientos(c.id!),
      new Promise(r => setTimeout(r, 400)),
    ])
    // Si mientras tanto se abrió otra cuenta, esta respuesta ya no aplica
    if (movCuentaId.value === c.id) movHistorial.value = data
  } catch {
    if (movCuentaId.value === c.id) toast.error('No se pudieron cargar los movimientos de la cuenta')
  } finally {
    if (movCuentaId.value === c.id) loadingMovimientos.value = false
  }
}

function cerrarMovimientoModal() {
  movModalVisible.value = false
  loadingMovimientos.value = false
  movCuentaId.value = null
  movCuenta.value = null
}

async function guardarMovimiento() {
  if (!movCuentaId.value || movMonto.value <= 0) return
  movGuardando.value = true
  try {
    const montoFirmado = movTipo.value === 'RETIRO' ? -movMonto.value : movMonto.value
    const { data } = await cuentasService.crearMovimiento(movCuentaId.value, montoFirmado, movDescripcion.value.trim() || undefined)
    const idx = cuentas.value.findIndex(c => c.id === movCuentaId.value)
    if (idx !== -1) cuentas.value[idx] = data
    cerrarMovimientoModal()
    toast.success('Movimiento registrado')
  } catch (err: any) {
    toast.error(err?.response?.data?.message || 'No se pudo registrar el movimiento')
  } finally {
    movGuardando.value = false
  }
}

watch(() => transferOrigenId.value, () => {
  if (transferDestinoId.value === transferOrigenId.value) 
    transferDestinoId.value = null
})

onMounted(cargar)
</script>

<style scoped>
.fade-up { font-variant-numeric: tabular-nums; }

/* ── Hero: total en cuentas ── */
.hero {
  display: grid;
  grid-template-columns: auto minmax(0, 1fr);
  align-items: center;
  gap: 2.5rem;
  margin-bottom: 1.25rem;
  padding: 1.6rem 1.75rem;
  border: 1px solid color-mix(in srgb, var(--c-need) 18%, var(--border));
  border-radius: var(--radius-card);
  background:
    radial-gradient(140% 160% at 0% 0%, color-mix(in srgb, var(--c-need) 12%, transparent), transparent 60%),
    linear-gradient(135deg, var(--surface) 0%, color-mix(in srgb, #1e3a8a 14%, var(--surface)) 100%);
  box-shadow: var(--shadow-card);
}
.hero-main  { display: flex; flex-direction: column; gap: 0.45rem; }
.hero-label { font-size: 0.66rem; font-weight: 500; color: var(--text-secondary); }
.hero-val {
  font-family: var(--ff-mono);
  font-size: 2.4rem; font-weight: 600; line-height: 1;
  color: var(--text-primary);
}
.hero-val.is-neg { color: var(--c-neg); }
.hero-sub { font-size: 0.72rem; color: var(--text-subtle); }

.hero-dist { min-width: 0; max-width: 520px; justify-self: end; width: 100%; }
.dist-bar { display: flex; gap: 3px; height: 10px; border-radius: 99px; overflow: hidden; background: var(--surface2); }
.dist-seg { height: 100%; min-width: 4px; }
.dist-legend { list-style: none; display: flex; flex-wrap: wrap; gap: 0.5rem 1.25rem; margin-top: 0.8rem; }
.dist-legend li { display: flex; align-items: center; gap: 0.45rem; font-size: 0.72rem; color: var(--text-secondary); }
.dist-dot  { width: 8px; height: 8px; border-radius: 99px; flex-shrink: 0; }
.dist-name { max-width: 160px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.dist-pct  { font-family: var(--ff-mono); color: var(--text-primary); }

/* Colores del historial (modal) */
.total-pos { color: var(--c-pos); }
.total-neg { color: var(--c-neg); }

/* ── Tarjetas de cuenta: se expanden para llenar el ancho ── */
.cuentas-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
  gap: 1rem;
}
.cuenta-card {
  display: flex; flex-direction: column; gap: 1.1rem;
  padding: 1.2rem 1.25rem 1.25rem;
  background: var(--surface); border: 1px solid var(--border); border-radius: var(--radius-card);
  box-shadow: var(--shadow-card);
  transition: border-color 0.2s ease;
}
.cuenta-card:hover { border-color: var(--border-hover); }

.cuenta-top  { display: flex; justify-content: space-between; align-items: center; gap: 0.5rem; }
.cuenta-tipo { display: flex; align-items: center; gap: 0.6rem; }
.cuenta-icon {
  display: grid; place-items: center;
  width: 36px; height: 36px; border-radius: 10px;
  color: var(--tc); background: color-mix(in srgb, var(--tc) 14%, transparent);
}
.tipo-badge {
  font-size: 0.62rem; font-weight: 500;
  padding: 0.2rem 0.6rem; border-radius: 999px;
  color: var(--tc); background: color-mix(in srgb, var(--tc) 12%, transparent);
}

.cuenta-actions {
  display: flex; gap: 0.1rem;
  opacity: 0; transition: opacity 0.15s ease;
}
.cuenta-card:hover .cuenta-actions,
.cuenta-card:focus-within .cuenta-actions { opacity: 1; }
@media (hover: none) { .cuenta-actions { opacity: 1; } }

.cuenta-body   { display: flex; flex-direction: column; gap: 0.3rem; }
.cuenta-nombre { font-size: 0.86rem; font-weight: 500; color: var(--text-secondary); }
.cuenta-saldo  {
  font-family: var(--ff-mono);
  font-size: 1.6rem; font-weight: 600;
  color: var(--text-primary);
}
.cuenta-saldo.is-neg { color: var(--c-neg); }
.cuenta-share { font-size: 0.68rem; color: var(--text-muted); }

.btn-mov {
  display: inline-flex; align-items: center; justify-content: center; gap: 0.4rem;
  width: 100%; min-height: 38px; margin-top: auto;
  font: inherit; font-size: 0.76rem; font-weight: 500;
  color: var(--text-primary);
  background: var(--surface2);
  border: 1px solid var(--border-hover);
  border-radius: var(--radius);
  cursor: pointer;
  transition: background 0.15s ease, border-color 0.15s ease, transform 0.1s ease;
}
.btn-mov:hover  { background: color-mix(in srgb, var(--accent) 14%, var(--surface2)); border-color: var(--accent); }
.btn-mov:active { transform: scale(0.98); }
.btn-mov:focus-visible { outline: none; box-shadow: var(--focus-ring); }
.icon-btn:hover         { color: var(--text-primary); background: var(--surface2); }
.icon-btn:focus-visible { opacity: 1; }
.empty-state-title { margin-top: 0.5rem; }

/* Modal */

.mov-historial { display: flex; flex-direction: column; gap: 0.3rem; }
.mov-historial-head { display: flex; justify-content: space-between; align-items: baseline; }
.mov-saldo-actual { font-size: 0.8rem; font-weight: 600; }
.mov-hint { font-size: 0.68rem; color: var(--text-muted); margin: -0.1rem 0 0.2rem; }
.mov-historial-list { max-height: 320px; overflow-y: auto; }
.mov-historial-row {
  display: flex; justify-content: space-between; gap: 0.5rem; font-size: 0.78rem; color: var(--text-secondary);
  padding: 0.5rem; border-bottom: 1px solid var(--border);
}
.mov-historial-row:last-child { border-bottom: none; }
/* Cargando movimientos: círculo girando */
.mov-loading {
  display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 12px;
  min-height: 160px;
  font-size: 0.8125rem; color: var(--text-muted);
}
.mov-spinner {
  width: 28px; height: 28px; border-radius: 50%;
  border: 2.5px solid var(--surface2);
  border-top-color: var(--accent-strong);
  animation: movSpin 0.7s linear infinite;
}
@keyframes movSpin { to { transform: rotate(360deg); } }
@media (prefers-reduced-motion: reduce) { .mov-spinner { animation-duration: 1.6s; } }
.mov-row-main { min-width: 0; flex: 1; }
.mov-historial-row { align-items: center; }
.mov-row-action { width: 26px; flex-shrink: 0; display: flex; justify-content: flex-end; }
.mov-row-action .icon-btn { width: 26px; height: 26px; }
/* Solo en equipos con mouse: el 🗑️ aparece al pasar sobre la fila o al llegar con Tab.
   En celular (sin hover) se queda siempre visible, si no no habría forma de borrar. */
@media (hover: hover) {
  .mov-row-action .icon-btn { opacity: 0; transition: opacity 0.15s ease; }
  .mov-historial-row:hover .mov-row-action .icon-btn,
  .mov-row-action .icon-btn:focus-visible { opacity: 1; }
}
.mov-row-nums { display: flex; flex-direction: column; align-items: flex-end; white-space: nowrap; }
.mov-row-saldo { font-size: 0.62rem; color: var(--text-muted); }
.mov-tag {
  display: inline-block; font-size: 0.6rem; font-weight: 600; padding: 0.05rem 0.3rem;
  border-radius: 4px; margin-right: 0.35rem; vertical-align: middle;
  background: var(--surface2); color: var(--text-muted);
}
.mov-tag--ingreso { background: color-mix(in srgb, var(--accent) 12%, transparent); color: var(--accent); }
.mov-tag--gasto   { background: color-mix(in srgb, var(--red) 12%, transparent); color: var(--red); }
.skeleton-row {
  height: 64px;
}

@media (max-width: 768px) {
  .hero { grid-template-columns: 1fr; gap: 1.25rem; padding: 1.3rem 1.25rem; }
  .hero-dist { justify-self: stretch; max-width: none; }
  .hero-val { font-size: 2rem; }
}

@media (max-width: 500px) {
  .btn-new-account { width: 100%; }
  .cuentas-grid { grid-template-columns: 1fr; }
}
</style>
