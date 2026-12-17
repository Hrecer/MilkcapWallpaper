import { defineStore } from 'pinia'
import { ref } from 'vue'
import { api } from '@/api'
import { useWallpaperStore } from './wallpaper'
import { useHistoryStore } from './history'
import type { WallpaperPreviewMediaDto } from '@/types/contract'

export const usePreviewStore = defineStore('preview', () => {
  const visible = ref(false)
  const loading = ref(false)
  const applying = ref(false)
  const media = ref<WallpaperPreviewMediaDto | null>(null)
  const error = ref('')

  let requestToken = 0

  async function open(guid: string) {
    const token = ++requestToken
    visible.value = true
    loading.value = true
    applying.value = false
    error.value = ''
    media.value = null
    try {
      const result = await api.wallpaper.getPreviewMedia(guid)
      if (token !== requestToken) return
      media.value = result
    } catch (cause) {
      if (token !== requestToken) return
      error.value = cause instanceof Error ? cause.message : String(cause)
    } finally {
      if (token === requestToken) loading.value = false
    }
  }

  function close() {
    requestToken += 1
    visible.value = false
    loading.value = false
    applying.value = false
    media.value = null
    error.value = ''
  }

  async function apply() {
    if (!media.value || applying.value || !media.value.hasMedia) return
    applying.value = true
    try {
      await api.wallpaper.setWallpaper(media.value.guid, true)
      close()
      await Promise.allSettled([useWallpaperStore().refresh(), useHistoryStore().load()])
    } finally {
      applying.value = false
    }
  }

  return { visible, loading, applying, media, error, open, close, apply }
})
