<template>
  <div class="donut-wrap">
    <canvas ref="canvasRef" />
    <div v-if="centerLabel" class="donut-center">
      <div class="donut-pct">{{ centerLabel }}</div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { ref, onMounted, watch, onBeforeUnmount } from 'vue'
import { Chart, DoughnutController, ArcElement, Tooltip } from 'chart.js'
import { fmtCOP } from '@/utils'
import { useAppearance } from '@/composables/useAppearance'

const { theme } = useAppearance()
Chart.register(DoughnutController, ArcElement, Tooltip)

const props = defineProps<{
  data: number[]
  labels: string[]
  colors: string[]
  centerLabel?: string
}>()

const canvasRef = ref<HTMLCanvasElement>()
let chart: Chart | null = null

// Se lee desde el canvas (no desde <html>) para heredar variables definidas
// en un contenedor, como --split-fijos en .dash
function cssVar(name: string) {
  return getComputedStyle(canvasRef.value!).getPropertyValue(name).trim()
}

// El canvas no entiende 'var(--x)': lo traduce al color real
function resolverColor(c: string) {
  if (c.startsWith('var(')) return cssVar(c.slice(4, -1))
  return c
}

function buildChart() {
  if (!canvasRef.value) return
  chart?.destroy()
  chart = new Chart(canvasRef.value, {
    type: 'doughnut',
    data: {
      labels: props.labels,
      datasets: [{
        // Una porción negativa (gastaste más de lo que entró) no se puede dibujar
        data: props.data.map(v => Math.max(0, v)),
        backgroundColor: props.colors.map(resolverColor),
        borderWidth: 0,
        hoverOffset: 4,
      }]
    },
    options: {
      responsive: true,
      maintainAspectRatio: true,
      cutout: '72%',
      plugins: {
        legend: { display: false },
        // Mismo estilo que BarChart. El tooltip se dibuja dentro del canvas (160px):
        // el nombre va en el título y el cuerpo lleva solo el monto, para que quepa
        tooltip: {
          backgroundColor: cssVar('--surface'),
          borderColor: cssVar('--border-hover'),
          borderWidth: 1,
          titleColor: cssVar('--text-primary'),
          bodyColor: cssVar('--text-secondary'),
          titleFont: { size: 11 },
          bodyFont: { size: 11 },
          padding: 8,
          cornerRadius: 8,
          displayColors: false,
          callbacks: {
            label: (ctx) => fmtCOP(ctx.raw as number),
          },
        },
      }
    }
  })
}

onMounted(buildChart)
watch([theme, () => props.data, () => props.labels, () => props.colors], buildChart, { deep: true })
onBeforeUnmount(() => chart?.destroy())
</script>

<style scoped>
.donut-wrap {
  position: relative;
  width: 160px;
  height: 160px;
  flex-shrink: 0;
}
/* El canvas va encima del texto central: es transparente en el hueco, así que el %
   se sigue viendo, pero el tooltip (que Chart.js dibuja en el canvas) lo tapa */
.donut-wrap canvas {
  position: relative;
  z-index: 1;
}
.donut-center {
  position: absolute;
  inset: 0;
  display: flex;
  align-items: center;
  justify-content: center;
  pointer-events: none;
}
.donut-pct {
  font-size: 1.1rem;
  font-weight: 600;
  color: var(--text-primary);
}
</style>
