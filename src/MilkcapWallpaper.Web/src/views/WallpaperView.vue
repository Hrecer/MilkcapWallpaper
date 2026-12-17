<script setup lang="ts">
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from 'vue'
import type { ComponentPublicInstance } from 'vue'
import { ArrowUp, ChevronDown, ChevronLeft, Leaf, Loader2, Search, SearchX, X } from 'lucide-vue-next'
import WallpaperCard from '@/components/wallpaper/WallpaperCard.vue'
import WallpaperSkeleton from '@/components/wallpaper/WallpaperSkeleton.vue'
import { useWallpaperStore } from '@/stores/wallpaper'

const wallpaper = useWallpaperStore()
const keyword = ref('')
const scroller = ref<HTMLElement | null>(null)
const tabsEl = ref<HTMLElement | null>(null)
const showBackTop = ref(false)
const loadingMore = ref(false)
const initialLoaded = ref(false)

const isSearchView = computed(() => wallpaper.state.isSearchView)
const showSkeleton = computed(() => !initialLoaded.value || (wallpaper.state.isLoading && !wallpaper.state.items.length))
const noMore = computed(() => wallpaper.state.items.length >= wallpaper.state.storageItems.length)

// 分类下划线：测量当前标签位置，用 transform 过渡滑动
const tabEls = new Map<number, HTMLElement>()
const indicator = ref({ left: 0, width: 0, visible: false })
const indicatorStyle = computed(() => ({
  left: `${indicator.value.left}px`,
  width: `${indicator.value.width}px`,
  opacity: indicator.value.visible ? 1 : 0,
}))

function setTabRef(index: number, el: Element | ComponentPublicInstance | null) {
  if (el instanceof HTMLElement) tabEls.set(index, el)
  else tabEls.delete(index)
}

function updateIndicator() {
  const el = tabEls.get(wallpaper.state.selectedCategoryIndex)
  if (!el) {
    indicator.value.visible = false
    return
  }
  indicator.value = {
    left: el.offsetLeft + 14,
    width: Math.max(0, el.offsetWidth - 28),
    visible: true,
  }
}

let resizeObserver: ResizeObserver | null = null

function scrollToTop() {
  scroller.value?.scrollTo({ top: 0, behavior: 'smooth' })
  showBackTop.value = false
}

async function onMountedLoad() {
  try {
    // 切换过程中挂载页面时跳过重复拉取，由切换流程负责刷新状态。
    if (!wallpaper.busy) {
      await wallpaper.load()
    }
    if (!wallpaper.state.categories.length) {
      await wallpaper.switchType(wallpaper.state.kind)
    }
    if (!wallpaper.state.items.length) {
      await wallpaper.selectCategory(wallpaper.state.selectedCategoryIndex >= 0 ? wallpaper.state.selectedCategoryIndex : 0)
    }
    while (wallpaper.state.isLoading) {
      await new Promise((resolve) => setTimeout(resolve, 1500))
      await wallpaper.load()
    }
  } finally {
    initialLoaded.value = true
    await nextTick()
    updateIndicator()
    if (scroller.value) scroller.value.scrollTop = 0
  }
}

onMounted(() => {
  void onMountedLoad()
  if (tabsEl.value) {
    resizeObserver = new ResizeObserver(() => updateIndicator())
    resizeObserver.observe(tabsEl.value)
  }
})

onBeforeUnmount(() => {
  resizeObserver?.disconnect()
  resizeObserver = null
})

watch(
  () => [isSearchView.value, wallpaper.state.selectedCategoryIndex, wallpaper.state.categories.join('|')],
  async () => {
    await nextTick()
    updateIndicator()
  },
)

watch(
  () => wallpaper.state.selectedCategoryIndex,
  () => {
    // 切换分类时立即回到顶部，避免滚动动画与内容替换相互干扰。
    void nextTick(() => {
      if (scroller.value) scroller.value.scrollTop = 0
      showBackTop.value = false
    })
  },
)

// 滚动接近底部时加载下一页；追加后若仍贴近底部则继续加载。
async function onScroll() {
  const el = scroller.value
  if (!el) return
  showBackTop.value = el.scrollTop > 400
  if (loadingMore.value || wallpaper.busy || wallpaper.state.isLoading) return
  if (isSearchView.value) return
  if (wallpaper.state.items.length >= wallpaper.state.storageItems.length) return
  const ratio = (el.scrollTop + el.clientHeight) / el.scrollHeight
  if (ratio <= 0.9) return
  loadingMore.value = true
  try {
    await wallpaper.loadNextPage()
    await nextTick()
    const el2 = scroller.value
    if (el2 && wallpaper.state.items.length < wallpaper.state.storageItems.length) {
      const next = (el2.scrollTop + el2.clientHeight) / el2.scrollHeight
      if (next > 0.9) void onScroll()
    }
  } finally {
    loadingMore.value = false
  }
}

function submitSearch() {
  const kw = keyword.value.trim()
  if (!kw) return
  void wallpaper.search(kw)
  void nextTick(scrollToTop)
}

async function exitSearch() {
  await wallpaper.exitSearch()
  await nextTick()
  updateIndicator()
  scrollToTop()
}

function clearKeyword() {
  keyword.value = ''
  if (isSearchView.value) void exitSearch()
}

function apply(guid: string) {
  void wallpaper.setWallpaper(guid)
}

function preview(guid: string) {
  void wallpaper.previewWallpaper(guid)
}

function stop() {
  void wallpaper.stopWallpaper()
}
</script>

<template>
  <div class="relative flex h-full min-h-0 flex-col px-7 pb-4 pt-1">
    <!-- 唯一一行内容工具栏：分类文字标签（或搜索结果） + 搜索框 -->
    <div class="flex h-11 shrink-0 items-center gap-3">
      <template v-if="isSearchView">
        <button
          type="button"
          data-testid="wallpaper-search-exit"
          class="flex h-8 shrink-0 items-center gap-1 rounded-full bg-[#e9f5ee] px-3 text-[13px] text-[#145c42] transition-colors duration-150 hover:bg-[#ddefe5]"
          @click="exitSearch"
        >
          <ChevronLeft
            class="h-4 w-4"
            stroke-width="2"
          />
          {{ $t('Back') }}
        </button>
        <p class="min-w-0 truncate text-[13.5px] text-[#6c7d73]">
          {{ $t('WallpaperSearchPrefix') }}
          <span class="mx-1 font-semibold text-[#1c2a23]">「{{ wallpaper.state.searchKeyword }}」</span>
          {{ $t('WallpaperSearchSuffix') }}
        </p>
        <span class="shrink-0 rounded-full bg-[#e9f5ee] px-2.5 py-1 text-[11.5px] font-medium text-[#0f9f6e]">
          {{ wallpaper.state.items.length }} {{ $t('WallpaperCountUnit') }}
        </span>
      </template>

      <template v-else>
        <div
          ref="tabsEl"
          class="no-scrollbar relative flex min-w-0 flex-1 items-center gap-1 self-stretch overflow-x-auto pr-2"
        >
          <button
            v-for="(category, index) in wallpaper.state.categories"
            :key="index"
            :ref="(el) => setTabRef(index, el)"
            type="button"
            :data-testid="`wallpaper-category-${index}`"
            class="relative h-9 shrink-0 rounded-lg px-3.5 text-[14px] transition-colors duration-150"
            :class="wallpaper.state.selectedCategoryIndex === index
              ? 'font-semibold text-[#145c42]'
              : 'text-[#6c7d73] hover:bg-[#eef8f1] hover:text-[#1c2a23]'"
            @click="wallpaper.selectCategory(index)"
          >
            {{ category }}
          </button>
          <span
            class="pointer-events-none absolute bottom-[3px] h-[3px] rounded-full bg-gradient-to-r from-[#12b981] to-[#0f9f6e] transition-[left,width,opacity] duration-300"
            :style="indicatorStyle"
            style="transition-timing-function: cubic-bezier(0.22, 1, 0.36, 1)"
            aria-hidden="true"
          />
        </div>
      </template>

      <Loader2
        v-if="wallpaper.switching"
        class="h-4 w-4 shrink-0 animate-spin text-[#9fc9b4]"
      />

      <label class="relative ml-auto flex h-9 w-[220px] shrink-0 items-center rounded-full bg-white/85 ring-1 ring-[#e1ebe4] transition-shadow duration-200 focus-within:ring-[#9fd4b8] focus-within:shadow-[0_0_0_3px_rgba(16,185,129,0.08)]">
        <Search
          class="ml-3 h-4 w-4 shrink-0 text-[#8a9a91]"
          stroke-width="1.8"
        />
        <input
          v-model="keyword"
          data-testid="wallpaper-search"
          maxlength="8"
          class="h-full w-full bg-transparent pl-2 pr-1 text-[12.5px] text-[#1c2a23] outline-none placeholder:text-[#9aa8a0]"
          :placeholder="$t('EnterKeywordsSearch')"
          @keydown.enter="submitSearch"
        >
        <button
          v-if="keyword"
          type="button"
          class="mr-2 grid h-5 w-5 shrink-0 place-items-center rounded-full text-[#8a9a91] transition-colors duration-150 hover:bg-[#e9f5ee] hover:text-[#145c42]"
          aria-label="清空搜索"
          @click="clearKeyword"
        >
          <X class="h-3.5 w-3.5" />
        </button>
      </label>
    </div>

    <!-- 搜索空结果 -->
    <div
      v-if="wallpaper.state.isSearchEmpty"
      data-testid="wallpaper-empty"
      class="view-enter flex min-h-0 flex-1 flex-col items-center justify-center gap-5 pb-10"
    >
      <div class="relative grid h-20 w-20 place-items-center rounded-full bg-[#e9f5ee] text-[#0f9f6e]">
        <SearchX
          class="h-8 w-8"
          stroke-width="1.6"
        />
        <span class="absolute -right-1.5 top-2 h-2.5 w-2.5 rounded-full bg-[#cfe9db]" />
        <span class="absolute -left-2 bottom-3 h-1.5 w-1.5 rounded-full bg-[#dceee4]" />
      </div>
      <div class="text-center">
        <p class="text-[15px] font-medium text-[#24352c]">
          {{ $t('NotFound') }}
        </p>
        <p class="mt-1.5 text-[13px] text-[#8a9a91]">
          {{ $t('TryOther') }}
        </p>
      </div>
      <button
        type="button"
        class="h-9 rounded-full bg-[#0f9f6e] px-5 text-[13px] font-medium text-white shadow-[0_8px_20px_-8px_rgba(15,159,110,0.6)] transition hover:bg-[#0d8f63] active:scale-[0.97]"
        @click="exitSearch"
      >
        {{ $t('BackToAllWallpapers') }}
      </button>
    </div>

    <!-- 壁纸网格 -->
    <div
      v-else
      ref="scroller"
      class="relative min-h-0 flex-1 overflow-y-auto"
      @scroll.passive="onScroll"
    >
      <div class="grid grid-cols-[repeat(auto-fill,minmax(240px,1fr))] gap-x-4 gap-y-7 pb-2">
        <template v-if="showSkeleton">
          <WallpaperSkeleton
            v-for="n in 8"
            :key="`skeleton-${n}`"
          />
        </template>
        <template v-else>
          <!-- 按索引复用卡片 DOM，减少分类或搜索结果切换时的重建开销。 -->
          <WallpaperCard
            v-for="(item, index) in wallpaper.state.items"
            :key="index"
            :item="item"
            :active="wallpaper.state.activeWallpaperGuid === item.guid"
            @preview="preview(item.guid)"
            @apply="apply(item.guid)"
            @stop="stop"
          />
        </template>
      </div>

      <div
        v-if="!isSearchView && !showSkeleton"
        class="flex h-14 items-center justify-center gap-2.5 text-[12px] text-[#8a9a91]"
      >
        <div
          v-if="loadingMore"
          class="flex items-center gap-2"
        >
          <Loader2 class="h-3.5 w-3.5 animate-spin" />
          {{ $t('LoadingMore') }}
        </div>
        <template v-else-if="noMore">
          <Leaf
            class="h-3.5 w-3.5 text-[#a8c7b4]"
            stroke-width="1.8"
          />
          <span>{{ $t('NoMore') }}</span>
        </template>
        <template v-else>
          <span class="h-px w-12 bg-gradient-to-r from-transparent to-[#d9e8df]" />
          <span class="flex items-center gap-1.5">
            <ChevronDown class="bounce-soft h-3.5 w-3.5 text-[#a8b6ae]" />
            {{ $t('ScrollForMore') }}
          </span>
          <span class="h-px w-12 bg-gradient-to-l from-transparent to-[#d9e8df]" />
        </template>
      </div>
    </div>

    <!-- 返回顶部 -->
    <Transition name="backtop">
      <button
        v-if="showBackTop"
        type="button"
        data-testid="wallpaper-back-top"
        class="absolute bottom-5 right-7 grid h-11 w-11 place-items-center rounded-full bg-white/85 text-[#0f9f6e] shadow-[0_10px_24px_-10px_rgba(15,159,110,0.45)] ring-1 ring-[#dcebe2] backdrop-blur transition-[scale] duration-200 hover:scale-105 active:scale-95"
        @click="scrollToTop"
      >
        <ArrowUp
          class="h-4 w-4"
          stroke-width="2"
        />
      </button>
    </Transition>
  </div>
</template>
