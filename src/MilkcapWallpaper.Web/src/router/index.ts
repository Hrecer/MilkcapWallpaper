import { createRouter, createWebHashHistory } from 'vue-router'
import HistoryView from '@/views/HistoryView.vue'
import WallpaperView from '@/views/WallpaperView.vue'
import SettingsView from '@/views/SettingsView.vue'

export const router = createRouter({
  history: createWebHashHistory(),
  routes: [
    { path: '/', redirect: { name: 'wallpaper' } },
    { path: '/wallpaper', name: 'wallpaper', component: WallpaperView },
    { path: '/history', name: 'history', component: HistoryView },
    { path: '/settings', name: 'settings', component: SettingsView },
  ],
})
