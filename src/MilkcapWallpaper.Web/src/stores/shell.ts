import { defineStore } from 'pinia'
import { api } from '@/api'

export const useShellStore = defineStore('shell', () => {
  async function guarded(fn: () => Promise<unknown>, label: string) {
    try {
      await fn()
    } catch (error) {
      console.error(`[shell] ${label} failed`, error)
    }
  }

  const minimizeHost = () => guarded(() => api.shell.minimizeHost(), 'minimizeHost')
  const toggleMaximizeHost = () => guarded(() => api.shell.toggleMaximizeHost(), 'toggleMaximizeHost')
  const beginDragHost = () => guarded(() => api.shell.beginDragHost(), 'beginDragHost')
  const closeHost = () => guarded(() => api.shell.closeHost(), 'closeHost')

  return { minimizeHost, toggleMaximizeHost, beginDragHost, closeHost }
})
