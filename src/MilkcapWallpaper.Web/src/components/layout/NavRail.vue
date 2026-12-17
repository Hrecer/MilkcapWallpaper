<script setup lang="ts">
import type { Component } from 'vue'
import { computed } from 'vue'
import { CupSoda, History as HistoryIcon, Image as ImageIcon, Play, Settings } from 'lucide-vue-next'
import type { PageTab, WallpaperKind } from '@/types/contract'

const props = defineProps<{ page: PageTab; kind: WallpaperKind; disabled?: boolean }>()
const emit = defineEmits<{ selectPage: [tab: PageTab]; selectKind: [kind: WallpaperKind] }>()

const kinds: { key: WallpaperKind; labelKey: string; icon: Component }[] = [
  { key: 'dynamic', labelKey: 'Dynamic', icon: Play },
  { key: 'static', labelKey: 'Static', icon: ImageIcon },
]

const onWallpaper = computed(() => props.page === 'wallpaper')
const onHistory = computed(() => props.page === 'history')
const thumbIndex = computed(() => {
  if (onHistory.value) return 2
  return props.kind === 'static' ? 1 : 0
})
// 使用内联 transform 控制滑块位置，确保跨版本表现一致。
const thumbStyle = computed(() => ({
  transform: `translateY(${thumbIndex.value * 60}px)`,
  opacity: onWallpaper.value || onHistory.value ? 1 : 0,
  transition: 'transform 220ms cubic-bezier(0.22, 1, 0.36, 1), opacity 180ms ease',
}))
</script>

<template>
  <aside
    class="flex h-full w-[72px] shrink-0 flex-col items-center border-r border-[#e3ece6]/80 bg-[#fbfdfb]/70 pt-3 pb-4"
  >
    <span
      class="grid h-9 w-9 place-items-center rounded-xl bg-[#eef8f1] text-[#0f9f6e] ring-1 ring-[#dcebe2]"
      aria-hidden="true"
    >
      <CupSoda
        class="h-[18px] w-[18px]"
        stroke-width="1.9"
      />
    </span>

    <!-- 一级导航：动态 / 静态 / 历史 -->
    <div class="relative mt-7 w-12 rounded-2xl bg-[#e9f5ee]/90 p-1 ring-1 ring-[#dcebe2]/70">
      <span
        class="will-change-transform absolute inset-x-1 top-1 h-[56px] rounded-xl bg-gradient-to-b from-[#12b981] to-[#0f9f6e] shadow-[0_6px_16px_-6px_rgba(15,159,110,0.55)]"
        :style="thumbStyle"
        aria-hidden="true"
      />
      <div class="relative flex flex-col gap-1">
        <button
          v-for="item in kinds"
          :key="item.key"
          type="button"
          :data-testid="`wallpaper-type-${item.key}`"
          :disabled="disabled"
          :aria-pressed="onWallpaper && kind === item.key"
          class="relative flex h-[56px] w-10 flex-col items-center justify-center gap-1 rounded-xl text-[10.5px] transition-colors duration-200 focus-visible:ring-2 focus-visible:ring-[#9fd4b8] focus-visible:outline-none"
          :class="onWallpaper && kind === item.key ? 'font-medium text-white' : 'text-[#5f7468] hover:text-[#145c42]'"
          @click="emit('selectKind', item.key)"
        >
          <component
            :is="item.icon"
            class="h-[18px] w-[18px]"
            stroke-width="1.9"
          />
          <span>{{ $t(item.labelKey) }}</span>
        </button>

        <button
          type="button"
          data-testid="wallpaper-nav-history"
          :disabled="disabled"
          :aria-pressed="onHistory"
          class="relative flex h-[56px] w-10 flex-col items-center justify-center gap-1 rounded-xl text-[10.5px] transition-colors duration-200 focus-visible:ring-2 focus-visible:ring-[#9fd4b8] focus-visible:outline-none"
          :class="onHistory ? 'font-medium text-white' : 'text-[#5f7468] hover:text-[#145c42]'"
          @click="emit('selectPage', 'history')"
        >
          <HistoryIcon
            class="h-[18px] w-[18px]"
            stroke-width="1.9"
          />
          <span>{{ $t('History') }}</span>
        </button>
      </div>
    </div>

    <button
      type="button"
      class="mt-auto flex h-[56px] w-12 flex-col items-center justify-center gap-1 rounded-xl transition-colors duration-200 focus-visible:ring-2 focus-visible:ring-[#9fd4b8] focus-visible:outline-none"
      :class="page === 'settings'
        ? 'bg-gradient-to-b from-[#12b981] to-[#0f9f6e] font-medium text-white shadow-[0_6px_16px_-6px_rgba(15,159,110,0.55)]'
        : 'text-[#71837a] hover:bg-white/80 hover:text-[#1c2a23]'"
      :aria-pressed="page === 'settings'"
      @click="emit('selectPage', 'settings')"
    >
      <Settings
        class="h-[18px] w-[18px]"
        stroke-width="1.8"
      />
      <span class="text-[10.5px]">{{ $t('TabSettingHeader') }}</span>
    </button>
  </aside>
</template>
