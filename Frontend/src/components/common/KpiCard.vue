<template>
  <div class="kpi">
    <div class="kpi-label">{{ label }}</div>
    <div class="kpi-value" :style="{ color: color }">{{ fmtCOP(props.value) }}</div>
    <div v-if="sub" class="kpi-sub">{{ sub }}</div>
  </div>
</template>

<script setup lang="ts">
import { fmtCOP } from '@/utils'

const props = defineProps<{
  label: string
  value: number
  color?: string
  sub?: string
}>()
</script>

<style scoped>
.kpi {
  background: var(--surface);
  border: 1px solid var(--border);
  border-radius: var(--radius-card);
  padding: 1rem 1.1rem;
  box-shadow: var(--shadow-card);
}
.kpi-label {
  font-size: 0.62rem;
  font-weight: 400;
  color: var(--text-secondary);
  margin-bottom: 0.4rem;
}
.kpi-value {
  font-family: var(--ff-display);
  font-size: 1.3rem;
}
.kpi-sub {
  font-size: 0.65rem;
  margin-top: 0.25rem;
}
</style>