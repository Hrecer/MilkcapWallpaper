<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { History as HistoryIcon, Loader2, Trash2 } from 'lucide-vue-next'
import WallpaperCard from '@/components/wallpaper/WallpaperCard.vue'
import WallpaperSkeleton from '@/components/wallpaper/WallpaperSkeleton.vue'
import { useHistoryStore } from '@/stores/history'
import { usePreviewStore } from '@/stores/preview'

const MAX_HISTORY = 12
const router = useRouter()
const history = useHistoryStore()
const previewStore = usePreviewStore()
const initialLoaded = ref(history.loaded)

const showSkeleton = computed(() => !initialLoaded.value)
const isEmpty = computed(() => initialLoaded.value && !history.items.length)

async function loadHistory() {
  try {
    await history.load()
  } catch {
    // 读取失败时展示空态，不阻塞页面渲染。
  } finally {
    initialLoaded.value = true
  }
}

onMounted(() => {
  void loadHistory()
})

function apply(guid: string) {
  void history.apply(guid)
}

function preview(guid: string) {
  void previewStore.open(guid)
}

function stop() {
  void history.stop()
}

function clear() {
  void history.clear()
}

function explore() {
  void router.push({ name: 'wallpaper' })
}
</script>

<template>
  <div class="relative flex h-full min-h-0 flex-col px-7 pb-4 pt-1">
    <div class="flex h-11 shrink-0 items-center gap-3">
      <div class="flex min-w-0 flex-1 items-center gap-2.5">
        <span class="grid h-7 w-7 shrink-0 place-items-center rounded-lg bg-[#e9f5ee] text-[#0f9f6e] ring-1 ring-[#dcebe2]">
          <HistoryIcon
            class="h-[15px] w-[15px]"
            stroke-width="1.9"
          />
        </span>
        <span class="shrink-0 text-[14px] font-semibold text-[#145c42]">{{ $t('HistoryTitle') }}</span>
        <span
          data-testid="history-count"
          class="shrink-0 rounded-full bg-[#e9f5ee] px-2.5 py-1 text-[11.5px] font-medium text-[#0f9f6e]"
        >
          {{ history.items.length }} / {{ MAX_HISTORY }}
        </span>
        <span class="hidden min-w-0 truncate pl-1 text-[12px] text-[#8a9a91] xl:inline">{{ $t('HistoryHint') }}</span>
      </div>

      <button
        type="button"
        data-testid="history-clear"
        :disabled="!history.items.length || history.clearing"
        class="inline-flex h-9 shrink-0 items-center gap-1.5 rounded-xl border border-[#eed7d4] bg-white/85 px-3.5 text-[12.5px] font-medium text-[#b8443b] transition-colors duration-150 hover:border-[#e4bab5] hover:bg-[#fdf2f1] disabled:cursor-not-allowed disabled:opacity-40 disabled:hover:border-[#eed7d4] disabled:hover:bg-white/85"
        @click="clear"
      >
        <Loader2
          v-if="history.clearing"
          class="h-3.5 w-3.5 animate-spin"
        />
        <Trash2
          v-else
          class="h-3.5 w-3.5"
          stroke-width="1.8"
        />
        {{ history.clearing ? $t('ClearingHistory') : $t('ClearHistory') }}
      </button>
    </div>

    <div
      v-if="isEmpty"
      data-testid="history-empty"
      class="view-enter flex min-h-0 flex-1 flex-col items-center justify-center gap-5 pb-10"
    >
      <div class="relative grid h-20 w-20 place-items-center rounded-full bg-[#e9f5ee] text-[#0f9f6e]">
        <HistoryIcon
          class="h-8 w-8"
          stroke-width="1.6"
        />
        <span class="absolute -right-1.5 top-2 h-2.5 w-2.5 rounded-full bg-[#cfe9db]" />
        <span class="absolute -left-2 bottom-3 h-1.5 w-1.5 rounded-full bg-[#dceee4]" />
      </div>
      <div class="text-center">
        <p class="text-[15px] font-medium text-[#24352c]">
          {{ $t('HistoryEmpty') }}
        </p>
        <p class="mt-1.5 text-[13px] text-[#8a9a91]">
          {{ $t('HistoryEmptyHint') }}
        </p>
      </div>
      <button
        type="button"
        data-testid="history-explore"
        class="h-9 rounded-full bg-[#0f9f6e] px-5 text-[13px] font-medium text-white shadow-[0_8px_20px_-8px_rgba(15,159,110,0.6)] transition hover:bg-[#0d8f63] active:scale-[0.97]"
        @click="explore"
      >
        {{ $t('HistoryExplore') }}
      </button>
    </div>

    <div
      v-else
      class="relative min-h-0 flex-1 overflow-y-auto"
    >
      <div class="grid grid-cols-[repeat(auto-fill,minmax(240px,1fr))] gap-x-4 gap-y-7 pb-2">
        <template v-if="showSkeleton">
          <WallpaperSkeleton
            v-for="n in 4"
            :key="`history-skeleton-${n}`"
          />
        </template>
        <template v-else>
          <WallpaperCard
            v-for="(item, index) in history.items"
            :key="item.guid"
            :item="item"
            :active="history.activeWallpaperGuid === item.guid"
            :last-used="index === 0"
            :kind-label="$t(item.kind === 'dynamic' ? 'Dynamic' : 'Static')"
            :unavailable="!item.isAvailable"
            @preview="preview(item.guid)"
            @apply="apply(item.guid)"
            @stop="stop"
          />
        </template>
      </div>
    </div>
  </div>
</template>
