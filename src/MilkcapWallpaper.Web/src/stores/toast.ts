import { defineStore } from 'pinia'
import { ref } from 'vue'
import { on } from '@/api/bridge'
import type { PageToastEventArgs } from '@/types/contract'

export interface ToastItem extends PageToastEventArgs {
  id: number
}

let nextId = 1

export const useToastStore = defineStore('toast', () => {
  const items = ref<ToastItem[]>([])

  on<PageToastEventArgs>('toast', (data) => {
    const item: ToastItem = { ...data, id: nextId++ }
    items.value = [...items.value, item]
    window.setTimeout(() => dismiss(item.id), Math.max(1000, item.durationSeconds * 1000))
  })

  function dismiss(id: number) {
    items.value = items.value.filter((item) => item.id !== id)
  }

  return { items, dismiss }
})
