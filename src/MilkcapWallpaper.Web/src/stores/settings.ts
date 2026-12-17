import { defineStore } from 'pinia'
import { ref } from 'vue'
import { api } from '@/api'
import type {
  DynamicWallpaperSettingsDto,
  GeneralSettingsDto,
  WallpaperPackStateDto,
} from '@/types/contract'

const emptyGeneral: GeneralSettingsDto = {
  startWithoutOpenMain: false,
}

export const useSettingsStore = defineStore('settings', () => {
  const autoStart = ref(false)
  const autoUseWallpaper = ref(false)
  const general = ref<GeneralSettingsDto>({ ...emptyGeneral })
  const cacheSize = ref(0)
  const clearing = ref(false)
  const pack = ref<WallpaperPackStateDto>({ path: '', isValid: false })
  const packBusy = ref(false)
  const dynamic = ref<DynamicWallpaperSettingsDto>({
    autoPauseWhenFullScreen: false,
    autoPauseWhenMaximized: false,
    enableAutoSleep: false,
  })
  let loadTask: Promise<void> | null = null

  function load() {
    if (loadTask) return loadTask
    loadTask = (async () => {
      try {
        const [startup, withoutMain, generalState, cache, dynamicSettings, packState] = await Promise.all([
          api.settings.checkAutoStart(),
          api.config.getAutoSetWallpaperOnStart(),
          api.settings.getGeneralState(),
          api.settings.getWallpaperCacheState(),
          api.settings.getDynamicWallpaperSettings(),
          api.settings.getWallpaperPackState(),
        ])
        autoStart.value = startup
        autoUseWallpaper.value = withoutMain
        general.value = generalState
        cacheSize.value = cache.sizeBytes
        dynamic.value = dynamicSettings
        pack.value = packState
      } finally {
        loadTask = null
      }
    })()
    return loadTask
  }

  async function setAutoStart(value: boolean) {
    await api.settings.setAutoStart(value)
    autoStart.value = value
  }

  async function setGeneralField(field: keyof GeneralSettingsDto, value: boolean | number | string | null) {
    await api.settings.setGeneralField(field, value)
    ;(general.value as unknown as Record<string, unknown>)[field] = value
  }

  async function clearCache() {
    clearing.value = true
    try {
      await api.settings.clearWallpaperCache()
      cacheSize.value = (await api.settings.getWallpaperCacheState()).sizeBytes
    } finally {
      clearing.value = false
    }
  }

  async function setDynamic(field: keyof DynamicWallpaperSettingsDto, value: boolean) {
    const next = { ...dynamic.value, [field]: value }
    await api.settings.setDynamicWallpaperSettings(next)
    dynamic.value = next
  }

  async function choosePack() {
    if (packBusy.value) return
    packBusy.value = true
    try {
      pack.value = await api.settings.chooseWallpaperPackPath()
    } finally {
      packBusy.value = false
    }
  }

  return {
    autoStart,
    autoUseWallpaper,
    general,
    cacheSize,
    clearing,
    pack,
    packBusy,
    dynamic,
    load,
    setAutoStart,
    setGeneralField,
    clearCache,
    choosePack,
    setDynamic,
  }
})
