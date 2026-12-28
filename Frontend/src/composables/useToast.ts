import { ref } from 'vue'

type ToastType = 'success' | 'error' | 'info'

interface Toast {
  id: number
  message: string
  type: ToastType
  label?: string
  onClick?: () => void
}

const toasts = ref<Toast[]>([])
let _id = 0

export function useToast() {
  function push(message: string, type: ToastType, duration = 3200, label?: string, onClick?: () => void) {
    const id = _id++
    toasts.value.push({ id, message, type, label, onClick })
    setTimeout(() => dismiss(id), duration)
  }

  function dismiss(id: number) {
    toasts.value = toasts.value.filter(t => t.id !== id)
  }

  return {
    toasts,
    success: (m: string) => push(m, 'success'),
    error:   (m: string) => push(m, 'error'),
    info:    (m: string) => push(m, 'info'),
    withAction: (m: string, label: string, onClick: () => void) =>
      push(m, 'info', 5000, label, onClick),
    dismiss,
  }
}
