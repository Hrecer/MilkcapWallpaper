// 类型定义与桥接契约保持一致；字段名采用 camelCase。
// 对应后端定义：Contracts/*.cs 与 PageWebBridge.DispatchAsync。

export type PageTab = 'wallpaper' | 'history' | 'settings'
export type WallpaperKind = 'dynamic' | 'static'
export type ToastKind = 'info' | 'success' | 'warning' | 'error'

export interface WallpaperDto {
  guid: string
  name: string
  previewPath: string | null
  hasPreview: boolean
}

export interface WallpaperHistoryItemDto extends WallpaperDto {
  kind: WallpaperKind
  isAvailable: boolean
}

export interface WallpaperPreviewMediaDto {
  guid: string
  name: string
  kind: WallpaperKind
  previewUrl: string | null
  mediaUrl: string | null
  hasPreview: boolean
  hasMedia: boolean
}

export interface WallpaperHistoryStateDto {
  activeWallpaperGuid: string | null
  items: WallpaperHistoryItemDto[]
}

export interface WallpaperPageStateDto {
  kind: WallpaperKind
  isLoading: boolean
  isSearchView: boolean
  isSearchEmpty: boolean
  searchKeyword: string
  categories: string[]
  selectedCategoryIndex: number
  activeWallpaperGuid: string | null
  items: WallpaperDto[]
  storageItems: WallpaperDto[]
}

export interface WallpaperCacheStateDto {
  sizeBytes: number
}

export interface WallpaperPackStateDto {
  path: string
  isValid: boolean
}

export interface DynamicWallpaperSettingsDto {
  autoPauseWhenFullScreen: boolean
  autoPauseWhenMaximized: boolean
  enableAutoSleep: boolean
}

export interface GeneralSettingsDto {
  startWithoutOpenMain: boolean
}

export interface PageToastEventArgs {
  message: string
  durationSeconds: number
  kind: ToastKind
}

export interface BridgeApi {
  debug: {
    fireTestEvent(): Promise<void>
  }
  shell: {
    minimizeHost(): Promise<void>
    toggleMaximizeHost(): Promise<void>
    beginDragHost(): Promise<void>
    closeHost(): Promise<void>
  }
  config: {
    getAutoSetWallpaperOnStart(): Promise<boolean>
    setAutoSetWallpaperOnStart(value: boolean): Promise<void>
  }
  wallpaper: {
    getState(kind?: WallpaperKind): Promise<WallpaperPageStateDto>
    switchType(kind: WallpaperKind): Promise<void>
    selectCategory(index: number): Promise<void>
    search(keyword: string): Promise<void>
    exitSearch(): Promise<void>
    loadNextPage(): Promise<void>
    setWallpaper(guid: string, clickUse: boolean): Promise<boolean>
    stopWallpaper(): Promise<void>
    getPreviewMedia(guid: string): Promise<WallpaperPreviewMediaDto>
    getHistoryState(): Promise<WallpaperHistoryStateDto>
    clearHistory(): Promise<void>
  }
  settings: {
    checkAutoStart(): Promise<boolean>
    setAutoStart(enable: boolean): Promise<void>
    getWallpaperCacheState(): Promise<WallpaperCacheStateDto>
    clearWallpaperCache(): Promise<void>
    getWallpaperPackState(): Promise<WallpaperPackStateDto>
    chooseWallpaperPackPath(): Promise<WallpaperPackStateDto>
    getDynamicWallpaperSettings(): Promise<DynamicWallpaperSettingsDto>
    setDynamicWallpaperSettings(settings: DynamicWallpaperSettingsDto): Promise<void>
    getGeneralState(): Promise<GeneralSettingsDto>
    setGeneralField(field: string, value: boolean | number | string | null): Promise<void>
  }
}
