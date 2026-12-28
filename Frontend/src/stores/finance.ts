import { defineStore, acceptHMRUpdate } from 'pinia'
import { ref, computed } from 'vue'
import type { Gasto, Ingreso, Resumen, GastoCategoriaAnual, Categoria, Presupuesto, Meta, MovimientoMetaPayload, Cuenta } from '@/types'
import { gastosService, ingresosService, resumenService, categoriasService, presupuestosService, metasService, cuentasService } from '@/services/api'
import { useToast } from '@/composables/useToast'

export const useFinanceStore = defineStore('finance', () => {
  const gastos     = ref<Gasto[]>([])
  const ingresos   = ref<Ingreso[]>([])
  const resumen    = ref<Resumen | null>(null)
  const resumenAnterior = ref<Resumen | null>(null)
  const loading    = ref(false)
  // true si la última carga del mes falló (para no confundir "error" con "mes vacío")
  const errorCarga = ref(false)
  const categorias = ref<Categoria[]>([])
  const presupuestos = ref<Presupuesto[]>([])
  const metas      = ref<Meta[]>([])
  const cuentas    = ref<Cuenta[]>([])
  const tendencia  = ref<Resumen[]>([])
  const gastosPorCategoria = ref<GastoCategoriaAnual[]>([])

  const mesActual  = ref(new Date().getMonth() + 1)
  const anioActual = ref(new Date().getFullYear())
  const resumenAnual = ref<Resumen | null>(null)
  const promptRecurrentes         = ref(false)
  const promptIngresosRecurrentes = ref(false)
  const toast    = useToast()

  // Más recientes primero según la fecha del formulario (el día del gasto, no el día en que
  // se anotó). Mismo día: el último anotado arriba. Sin fecha (fijos copiados o cuotas aún
  // por cobrar): al final del mes.
  const ms = (f?: string) => (f ? Date.parse(f) || 0 : 0)
  const dia = (g: Gasto) => g.fecha?.slice(0, 10) ?? ''
  const porReciente = (a: Gasto, b: Gasto) =>
    dia(b).localeCompare(dia(a)) || ms(b.creadoEn) - ms(a.creadoEn)

  const gastosFijos     = computed(() => gastos.value.filter(g => g.tipo === 'FIJO').sort(porReciente))
  const gastosVariables = computed(() => gastos.value.filter(g => g.tipo === 'VARIABLE').sort(porReciente))
  const ingresosOrdenados = computed(() => [...ingresos.value].sort((a, b) => ms(b.creadoEn) - ms(a.creadoEn)))

  const categoriasActivas = computed(() => categorias.value.filter(c => c.activa))

  async function cargarCuentas() {
    const { data } = await cuentasService.getAll()
    cuentas.value = data
  }

  async function cargarCategorias() {
    const { data } = await categoriasService.getAll()
    categorias.value = data
  }

  async function agregarCategoria(cat: Omit<Categoria, 'id'>) {
    const { data } = await categoriasService.create(cat)
    categorias.value.push(data)
  }

  async function actualizarCategoria(id: string, cat: Omit<Categoria, 'id'>) {
    const { data } = await categoriasService.update(id, cat)
    const idx = categorias.value.findIndex(c => c.id === id)
    if (idx !== -1) categorias.value[idx] = data
  }

  async function eliminarCategoria(id: string) {
    await categoriasService.delete(id)
    categorias.value = categorias.value.filter(c => c.id !== id)
  }

  async function cargarDatos() {
    loading.value = true
    errorCarga.value = false
    gastos.value = []
    ingresos.value = []
    resumen.value = null
    resumenAnterior.value = null
    try {
      const mesAnterior  = mesActual.value === 1 ? 12 : mesActual.value - 1
      const anioAnterior = mesActual.value === 1 ? anioActual.value - 1 : anioActual.value

      const [rGastos, rIngresos, rResumen, rResumenAnterior, rGastosPrevio, rIngresosPrevio] = await Promise.all([
        gastosService.getAll(mesActual.value, anioActual.value),
        ingresosService.getAll(mesActual.value, anioActual.value),
        resumenService.get(mesActual.value, anioActual.value),
        resumenService.get(mesAnterior, anioAnterior),
        gastosService.getAll(mesAnterior, anioAnterior),
        ingresosService.getAll(mesAnterior, anioAnterior)
      ])

      gastos.value   = rGastos.data
      ingresos.value = rIngresos.data
      resumen.value  = rResumen.data
      resumenAnterior.value = rResumenAnterior.data
      promptRecurrentes.value = !gastos.value.some(g => g.esRecurrente)
  && rGastosPrevio.data.some(g => g.esRecurrente)
promptIngresosRecurrentes.value = !ingresos.value.some(i => i.esRecurrente)
  && rIngresosPrevio.data.some(i => i.esRecurrente)
  
    } catch (e) {
      console.error('Error cargando datos:', e)
      errorCarga.value = true
      toast.error('No se pudieron cargar tus datos. Revisa tu conexión e intenta de nuevo.')
      gastos.value   = []
      ingresos.value = []
      resumen.value  = null
      resumenAnterior.value = null
    } finally {
      loading.value = false
    }
  }

  async function agregarGasto(gasto: Omit<Gasto, 'id'>) {
    const { data } = await gastosService.create({
      ...gasto,
      mes: mesActual.value,
      anio: anioActual.value
    })
    gastos.value.push(data)
    await cargarResumen()
  }

  async function editarGasto(id: string, gasto: Omit<Gasto, 'id'>) {
    const { data } = await gastosService.update(id, { ...gasto, id, mes: mesActual.value, anio: anioActual.value })
    const idx = gastos.value.findIndex(g => g.id === id)
    if (idx !== -1) gastos.value[idx] = data
    await cargarResumen()
  }

  async function eliminarGasto(id: string) {
    await gastosService.delete(id)
    gastos.value = gastos.value.filter(g => g.id !== id)
    await cargarResumen()
  }

  function eliminarGastoConDeshacer(id: string) {
    const gasto = gastos.value.find(g => g.id === id)    // 1. copia
    if (!gasto) return

    gastos.value = gastos.value.filter(g => g.id !== id)  // 2. esconder

    const timer = setTimeout(async () => {                 // 3. esperar y borrar
      try {
        await gastosService.delete(id)
        await cargarResumen()
      } catch {
        gastos.value.push(gasto)
        toast.error('No se pudo eliminar el gasto')
      }
    }, 5000)

    return () => {               // 4. deshacer
      clearTimeout(timer)
      gastos.value.push(gasto)
    }
  }

  function eliminarIngresoConDeshacer(id: string) {
    const ingreso = ingresos.value.find(i => i.id === id)    // 1. copia
    if (!ingreso) return

    ingresos.value = ingresos.value.filter(i => i .id !== id)  // 2. esconder

    const timer = setTimeout(async () => {                 // 3. esperar y borrar
      try {
        await ingresosService.delete(id)
        await cargarResumen()
      } catch {
        ingresos.value.push(ingreso)
        toast.error('No se pudo eliminar el ingreso')
      }
    }, 5000)

    return () => {               // 4. deshacer
      clearTimeout(timer)
      ingresos.value.push(ingreso)
    }
  }

  async function cargarRecibo(file: File) {
    const { data } = await gastosService.importarRecibo(file)
    await cargarDatos()
    return data
  }

  async function importarGastos(filas: Omit<Gasto, 'id' | 'mes' | 'anio'>[]) {
    const { data } = await gastosService.importar(mesActual.value, anioActual.value, filas)
    await cargarDatos()
    return data.importados
  }

  async function copiarRecurrentes() {
    const { data } = await gastosService.copiarRecurrentes(mesActual.value, anioActual.value)
    gastos.value.push(...data)
    await cargarResumen()
    promptRecurrentes.value = false
    return data.length
  }

  async function agregarIngreso(ingreso: Pick<Ingreso, 'concepto' | 'monto' | 'esRecurrente' | 'cuentaId' | 'frecuencia' | 'diaPago'>) {
    const { data } = await ingresosService.create({
      ...ingreso,
      mes: mesActual.value,
      anio: anioActual.value
    })
    ingresos.value.push(data)
    await cargarResumen()
  }

  async function editarIngreso(id: string, ingreso: Pick<Ingreso, 'concepto' | 'monto' | 'esRecurrente' | 'cuentaId' | 'frecuencia' | 'diaPago'>) {
    const { data } = await ingresosService.update(id, { ...ingreso, id, mes: mesActual.value, anio: anioActual.value })
    const idx = ingresos.value.findIndex(i => i.id === id)
    if (idx !== -1) ingresos.value[idx] = data
    await cargarResumen()
  }

  async function eliminarIngreso(id: string) {
    await ingresosService.delete(id)
    ingresos.value = ingresos.value.filter(i => i.id !== id)
    await cargarResumen()
  }

  async function cargarResumen() {
    const { data } = await resumenService.get(mesActual.value, anioActual.value)
    resumen.value = data
  }

  async function cargarResumenAnual() {
    const { data } = await resumenService.getAnual(anioActual.value)
    resumenAnual.value = data
  }

  async function cargarTendencia() {
    const { data } = await resumenService.getTendencia(anioActual.value)
    tendencia.value = data
  }

  async function cargarGastosPorCategoria() {
    const { data } = await resumenService.getGastosPorCategoria(anioActual.value)
    gastosPorCategoria.value = data
  }

  function cambiarMes(mes: number, anio: number) {
    const anioAnterior = anioActual.value
    mesActual.value       = mes
    anioActual.value      = anio
    cargarDatos()
    if (anio !== anioAnterior) {
      cargarResumenAnual()
      cargarTendencia()
      cargarGastosPorCategoria()
    }
  }

  function descartarPromptRecurrentes() {
    promptRecurrentes.value = false
  }

  async function copiarIngresosRecurrentes() {
    const { data } = await ingresosService.copiarRecurrentes(mesActual.value, anioActual.value)
    ingresos.value.push(...data)
    await cargarResumen()
    promptIngresosRecurrentes.value = false
    return data.length
  }

  function descartarPromptIngresosRecurrentes() {
    promptIngresosRecurrentes.value = false
  }

  // Presupuestos
  async function cargarPresupuestos() {
    const { data } = await presupuestosService.getAll()
    presupuestos.value = data
  }

  async function guardarPresupuesto(categoria: string, limite: number) {
    const { data } = await presupuestosService.upsert({ categoria, limite })
    const idx = presupuestos.value.findIndex(p => p.categoria === categoria)
    if (idx !== -1) presupuestos.value[idx] = data
    else presupuestos.value.push(data)
  }

  async function eliminarPresupuesto(id: string) {
    await presupuestosService.delete(id)
    presupuestos.value = presupuestos.value.filter(p => p.id !== id)
  }

  // Metas
  async function cargarMetas() {
    const { data } = await metasService.getAll()
    metas.value = data
  }

  async function crearMeta(meta: Pick<Meta, 'nombre' | 'montoObjetivo' | 'fechaLimite' | 'cuentaId'>) {
    const { data } = await metasService.create(meta)
    metas.value.push(data)
  }

  async function editarMeta(id: string, meta: Pick<Meta, 'nombre' | 'montoObjetivo' | 'fechaLimite' | 'cuentaId'>) {
    const { data } = await metasService.update(id, meta)
    const idx = metas.value.findIndex(m => m.id === id)
    if (idx !== -1) metas.value[idx] = data
  }

  async function registrarMovimientoMeta(id: string, payload: MovimientoMetaPayload) {
    const { data } = await metasService.crearMovimiento(id, payload)
    const idx = metas.value.findIndex(m => m.id === id)
    if (idx !== -1) metas.value[idx] = data
    // El movimiento pudo crear un gasto o mover saldo entre cuentas: refrescar.
    const tocaCuentas = !!payload.cuentaOrigenId || payload.tipoRetiro === 'GASTO' || payload.tipoRetiro === 'TRANSFERENCIA'
    if (tocaCuentas) {
      await Promise.all([
        cargarCuentas(),
        payload.tipoRetiro === 'GASTO' ? cargarDatos() : Promise.resolve(),
      ])
    }
  }

  async function eliminarMeta(id: string) {
    await metasService.delete(id)
    metas.value = metas.value.filter(m => m.id !== id)
  }

  async function cargarHistorialMeta(id: string) {
    const { data } = await metasService.getHistorial(id)
    return data
  }

  return {
    gastos, ingresos, resumen, resumenAnterior, loading, errorCarga,
    mesActual, anioActual,
    promptRecurrentes, descartarPromptRecurrentes,
    promptIngresosRecurrentes, descartarPromptIngresosRecurrentes, copiarIngresosRecurrentes,
    gastosFijos, gastosVariables, ingresosOrdenados,
    categorias, categoriasActivas,
    cargarCategorias, agregarCategoria, actualizarCategoria, eliminarCategoria,
    resumenAnual, cargarResumenAnual,
    tendencia, cargarTendencia,
    gastosPorCategoria, cargarGastosPorCategoria,
    cargarDatos, agregarGasto, editarGasto, eliminarGasto, eliminarGastoConDeshacer, eliminarIngresoConDeshacer, copiarRecurrentes, importarGastos, importarRecibo: cargarRecibo,
    agregarIngreso, editarIngreso, eliminarIngreso, cambiarMes,
    presupuestos, cargarPresupuestos, guardarPresupuesto, eliminarPresupuesto,
    metas, cargarMetas, crearMeta, editarMeta, registrarMovimientoMeta, eliminarMeta, cargarHistorialMeta,
    cuentas, cargarCuentas,
  }
})

// En desarrollo, aplica los cambios del store sin recargar la página
if (import.meta.hot) import.meta.hot.accept(acceptHMRUpdate(useFinanceStore, import.meta.hot))
