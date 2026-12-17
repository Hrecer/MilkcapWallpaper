import { defineStore } from 'pinia'
import { ref } from 'vue'
import { api } from '@/api'
import { on } from '@/api/bridge'
import { useWallpaperStore } from './wallpaper'
import type { WallpaperHistoryItemDto } from '@/types/contract'

export const useHistoryStore = defineStore('history', () => {
  const items = ref<WallpaperHistoryItemDto[]>([])
  const activeWallpaperGuid = ref<string | null>(null)
  const busy = ref(false)
  const clearing = ref(false)
  const loaded = ref(false)
  const wallpaper = useWallpaperStore()

  async function load() {
    const state = await api.wallpaper.getHistoryState()
    items.value = state.items ?? []
    activeWallpaperGuid.value = state.activeWallpaperGuid ?? null
    loaded.value = true
  }

  async function refreshWallpaperState() {
    try {
      await wallpaper.load()
    } catch {
      // 主列表会在下次进入时重新加载，此处刷新失败不影响当前页面。
    }
  }

  async function run(action: () => Promise<unknown>) {
    if (busy.value) return
    busy.value = true
    try {
      await action()
      await load()
      await refreshWallpaperState()
    } finally {
      busy.value = false
    }
  }

  function apply(guid: string) {
    return run(() => api.wallpaper.setWallpaper(guid, true))
  }

  function preview(guid: string) {
    return run(() => api.wallpaper.previewWallpaper(guid))
  }

  function stop() {
    return run(() => api.wallpaper.stopWallpaper())
  }

  on('wallpaperStateChanged', () => {
    void load().catch(() => {})
    void refreshWallpaperState()
  })

  async function clear() {
    if (clearing.value || !items.value.length) return
    clearing.value = true
    try {
      await api.wallpaper.clearHistory()
      await load()
      await refreshWallpaperState()
    } finally {
      clearing.value = false
    }
  }

  return {
    items,
    activeWallpaperGuid,
    busy,
    clearing,
    loaded,
    load,
    apply,
    preview,
    stop,
    clear,
  }
})
