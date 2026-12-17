import { call } from './bridge'
import type { BridgeApi } from '@/types/contract'

export const api: BridgeApi = {
  debug: {
    fireTestEvent: () => call('debug.fireTestEvent'),
  },
  shell: {
    minimizeHost: () => call('shell.minimizeHost'),
    toggleMaximizeHost: () => call('shell.toggleMaximizeHost'),
    beginDragHost: () => call('shell.beginDragHost'),
    closeHost: () => call('shell.closeHost'),
  },
  config: {
    getAutoSetWallpaperOnStart: () => call('config.getAutoSetWallpaperOnStart'),
    setAutoSetWallpaperOnStart: (value) => call('config.setAutoSetWallpaperOnStart', { value }),
  },
  wallpaper: {
    getState: (kind = 'dynamic') => call('wallpaper.getState', { kind }),
    switchType: (kind) => call('wallpaper.switchType', { kind }),
    selectCategory: (index) => call('wallpaper.selectCategory', { index }),
    search: (keyword) => call('wallpaper.search', { keyword }),
    exitSearch: () => call('wallpaper.exitSearch'),
    loadNextPage: () => call('wallpaper.loadNextPage'),
    setWallpaper: (guid, clickUse) => call('wallpaper.setWallpaper', { guid, clickUse }),
    stopWallpaper: () => call('wallpaper.stopWallpaper'),
    previewWallpaper: (guid) => call('wallpaper.previewWallpaper', { guid }),
    getHistoryState: () => call('wallpaper.getHistoryState'),
    clearHistory: () => call('wallpaper.clearHistory'),
  },
  settings: {
    checkAutoStart: () => call('settings.checkAutoStart'),
    setAutoStart: (enable) => call('settings.setAutoStart', { enable }),
    getWallpaperCacheState: () => call('settings.getWallpaperCacheState'),
    clearWallpaperCache: () => call('settings.clearWallpaperCache'),
    getWallpaperPackState: () => call('settings.getWallpaperPackState'),
    chooseWallpaperPackPath: () => call('settings.chooseWallpaperPackPath'),
    getDynamicWallpaperSettings: () => call('settings.getDynamicWallpaperSettings'),
    setDynamicWallpaperSettings: (settings) => call('settings.setDynamicWallpaperSettings', { settings }),
    getGeneralState: () => call('settings.getGeneralState'),
    setGeneralField: (field, value) => call('settings.setGeneralField', { field, value }),
  },
}
