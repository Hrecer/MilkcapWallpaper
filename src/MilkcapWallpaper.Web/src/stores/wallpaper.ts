import { defineStore } from 'pinia'
import { ref } from 'vue'
import { api } from '@/api'
import type { WallpaperKind, WallpaperPageStateDto } from '@/types/contract'

export const useWallpaperStore = defineStore('wallpaper', () => {
  const state = ref<WallpaperPageStateDto>({
    kind: 'dynamic',
    isLoading: false,
    isSearchView: false,
    isSearchEmpty: false,
    searchKeyword: '',
    categories: [],
    selectedCategoryIndex: 0,
    activeWallpaperGuid: null,
    items: [],
    storageItems: [],
  })
  const busy = ref(false)
  // 切换类型/分类/搜索期间的视图态，供界面显示加载指示
  const switching = ref(false)
  let pollToken = 0

  function normalize(value: WallpaperPageStateDto): WallpaperPageStateDto {
    return {
      ...value,
      categories: value.categories ?? [],
      items: value.items ?? [],
      storageItems: value.storageItems ?? [],
    }
  }

  async function load(kind?: WallpaperKind) {
    state.value = normalize(await api.wallpaper.getState(kind))
  }

  async function refresh() {
    await load(state.value.kind)
  }

  // 统一封装桥接调用、状态刷新与预览轮询；busy 标志防止并发冲突。
  async function mutate(fn: () => Promise<unknown>) {
    if (busy.value) return
    busy.value = true
    switching.value = true
    pollToken += 1 // 终止此前的预览轮询，避免过期刷新覆盖当前状态
    try {
      await fn()
      await refresh()
      if (hasPendingPreviews()) void pollPendingPreviews()
    } finally {
      busy.value = false
      switching.value = false
    }
  }

  function switchType(kind: WallpaperKind) {
    return mutate(() => api.wallpaper.switchType(kind))
  }

  function selectCategory(index: number) {
    return mutate(() => api.wallpaper.selectCategory(index))
  }

  function search(keyword: string) {
    return mutate(() => api.wallpaper.search(keyword))
  }

  function exitSearch() {
    return mutate(() => api.wallpaper.exitSearch())
  }

  // 分页数据先返回，预览异步补齐；刷新后立即启动待定预览轮询。
  async function loadNextPage() {
    if (busy.value) return
    busy.value = true
    pollToken += 1
    try {
      const before = state.value.items.length
      await api.wallpaper.loadNextPage()
      await refresh()
      if (state.value.items.length > before && hasPendingPreviews(before)) {
        void pollPendingPreviews(before)
      }
    } finally {
      busy.value = false
    }
  }

  function hasPendingPreviews(fromIndex = 0): boolean {
    return state.value.items.slice(fromIndex).some((item) => !item.hasPreview)
  }

  // 轮询可见条目的预览状态直至就绪；状态变更时通过令牌终止旧轮询。
  async function pollPendingPreviews(fromIndex = 0) {
    const token = ++pollToken
    for (let i = 0; i < 12; i += 1) {
      await new Promise((resolve) => setTimeout(resolve, 1200))
      if (token !== pollToken) return
      await refresh()
      if (token !== pollToken) return
      if (!hasPendingPreviews(fromIndex)) return
    }
  }

  async function setWallpaper(guid: string) {
    await api.wallpaper.setWallpaper(guid, true)
    await refresh()
  }

  async function stopWallpaper() {
    await api.wallpaper.stopWallpaper()
    await refresh()
  }

  async function previewWallpaper(guid: string) {
    await api.wallpaper.previewWallpaper(guid)
  }

  return {
    state,
    busy,
    switching,
    load,
    refresh,
    switchType,
    selectCategory,
    search,
    exitSearch,
    loadNextPage,
    setWallpaper,
    stopWallpaper,
    previewWallpaper,
  }
})
