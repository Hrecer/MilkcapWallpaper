import { defineStore } from 'pinia'
import { ref } from 'vue'
import { call, isBridgeAvailable, on } from '@/api/bridge'

export const useConnectionStore = defineStore('connection', () => {
  const connected = ref(false)
  const lastError = ref('')

  async function checkConnection() {
    if (!isBridgeAvailable()) {
      connected.value = false
      lastError.value = 'WebView2 bridge unavailable'
      return
    }
    try {
      await call('debug.ping')
      connected.value = true
      lastError.value = ''
    } catch (error) {
      connected.value = false
      lastError.value = error instanceof Error ? error.message : String(error)
    }
  }

  on('ready', () => {
    void checkConnection()
  })

  return { connected, lastError, checkConnection }
})
