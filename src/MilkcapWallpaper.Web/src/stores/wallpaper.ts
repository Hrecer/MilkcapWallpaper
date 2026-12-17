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

  // 统一封装桥接调用与状态刷新；busy 标志防止并发冲突。
  async function mutate(fn: () => Promise<unknown>) {
    if (busy.value) return
    busy.value = true
    switching.value = true
    try {
      await fn()
      await refresh()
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

  // 追加下一页数据后立即刷新，图片地址随 DTO 一并返回，无需再轮询。
  async function loadNextPage() {
    if (busy.value) return
    busy.value = true
    try {
      await api.wallpaper.loadNextPage()
      await refresh()
    } finally {
      busy.value = false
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
  }
})
