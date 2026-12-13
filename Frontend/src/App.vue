<template>
  <template v-if="auth.isAuthenticated">
    <FullLayout />
  </template>
  <template v-else>
    <RouterView />
  </template>
  <ToastContainer />
</template>

<script setup lang="ts">
import FullLayout from '@/layouts/full-layout/FullLayout.vue'
import ToastContainer from '@/components/common/ToastContainer.vue'
import { RouterView } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { useAppearance } from '@/composables/useAppearance'

const auth = useAuthStore()
useAppearance()
</script>