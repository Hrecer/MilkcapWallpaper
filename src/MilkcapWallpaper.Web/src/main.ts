import { createApp } from 'vue'
import { createPinia } from 'pinia'
import { createI18n } from 'vue-i18n'
import App from './App.vue'
import { router } from './router'
import { call, on, eventLog } from './api/bridge'
import { api } from './api'
import { useSettingsStore } from './stores/settings'
import { useWallpaperStore } from './stores/wallpaper'
import zhCN from './locales/zh-CN.json'
import './style.css'

const i18n = createI18n({
  legacy: false,
  locale: 'zh-CN',
  messages: {
    'zh-CN': zhCN,
  },
})

const pinia = createPinia()
createApp(App).use(pinia).use(router).use(i18n).mount('#app')

const settings = useSettingsStore(pinia)
const wallpaper = useWallpaperStore(pinia)

declare global {
  interface Window {
    __pageWeb: {
      call: typeof call
      on: typeof on
      eventLog: typeof eventLog
      api: typeof api
      settings: typeof settings
      wallpaper: typeof wallpaper
    }
  }
}

if (import.meta.env.DEV) {
  window.__pageWeb = { call, on, eventLog, api, settings, wallpaper }
}
