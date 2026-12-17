<script setup lang="ts">
import { computed } from 'vue'
import { History as HistoryIcon, Image as ImageIcon, ImageOff, MonitorPlay } from 'lucide-vue-next'
import type { WallpaperDto } from '@/types/contract'

const props = defineProps<{
  item: WallpaperDto
  active: boolean
  lastUsed?: boolean
  kindLabel?: string
  unavailable?: boolean
}>()
const emit = defineEmits<{ preview: []; apply: []; stop: [] }>()

const image = computed(() => (!props.unavailable && props.item.hasPreview ? props.item.previewPath || '' : ''))

function onKeydown(event: KeyboardEvent) {
  if (props.unavailable) return
  if (event.key === 'Enter' || event.key === ' ') {
    event.preventDefault()
    emit('preview')
  }
}
</script>

<template>
  <!-- 卡片以细边框定义边界，不使用阴影，保持视觉轻量。 -->
  <div
    :data-testid="`wallpaper-${item.guid}`"
    class="group w-full select-none overflow-hidden border bg-white transition-colors duration-150 focus-visible:outline focus-visible:outline-2 focus-visible:outline-[#0f9f6e]"
    :class="[
      active ? 'border-[#0f9f6e]' : lastUsed ? 'border-[#5fae88] hover:border-[#3f9a73]' : 'border-[#a8c2b3] hover:border-[#6fa88b]',
      unavailable ? 'cursor-default' : 'cursor-pointer',
    ]"
    role="button"
    :aria-label="item.name"
    tabindex="0"
    @click="!unavailable && emit('preview')"
    @keydown="onKeydown"
  >
    <div class="relative aspect-video w-full overflow-hidden bg-[#eef5f0]">
      <span
        v-if="lastUsed"
        data-testid="wallpaper-last-used"
        class="pointer-events-none absolute left-2 top-2 z-10 inline-flex items-center gap-1 rounded-full bg-gradient-to-b from-[#12b981] to-[#0f9f6e] px-2.5 py-1 text-[11px] font-medium leading-none text-white shadow-[0_6px_16px_-6px_rgba(15,159,110,0.65)] ring-1 ring-white/40"
      >
        <HistoryIcon
          class="h-3 w-3"
          stroke-width="2"
        />
        {{ $t('LastUsed') }}
      </span>
      <span
        v-if="kindLabel"
        class="pointer-events-none absolute right-2 top-2 z-10 inline-flex items-center rounded-full bg-white/85 px-2 py-1 text-[10.5px] font-medium leading-none text-[#41544a] ring-1 ring-[#dcebe2] backdrop-blur-sm"
      >
        {{ kindLabel }}
      </span>

      <div
        v-if="unavailable"
        class="absolute inset-0 flex flex-col items-center justify-center gap-2 bg-[#eef3f0] text-[#8a9a91]"
      >
        <ImageOff
          class="h-6 w-6 opacity-70"
          stroke-width="1.5"
        />
        <span class="text-[11.5px] tracking-wide">{{ $t('Unavailable') }}</span>
      </div>

      <div
        v-else-if="!item.hasPreview"
        class="skeleton-shimmer absolute inset-0 flex flex-col items-center justify-center gap-2 bg-[#e9f3ed] text-[#8fb6a3]"
      >
        <ImageIcon
          class="h-6 w-6 opacity-70"
          stroke-width="1.5"
        />
        <span class="text-[11.5px] tracking-wide">{{ $t('Loading') }}</span>
      </div>

      <img
        v-else-if="image"
        :src="image"
        :alt="item.name"
        class="h-full w-full object-cover"
        decoding="async"
        loading="lazy"
        draggable="false"
      >
    </div>

    <!-- 名称与操作区域采用白底细分隔线，保持信息层级清晰。 -->
    <div class="flex h-11 items-center justify-between gap-3 border-t border-[#e7efe9] bg-white px-3 transition-colors duration-150 group-hover:bg-[#f7fbf9]">
      <p class="min-w-0 truncate text-[13px] font-semibold tracking-[0.01em] text-[#17261d] transition-colors duration-150 group-hover:text-[#0f9f6e]">
        {{ item.name }}
      </p>

      <span
        v-if="unavailable"
        class="flex shrink-0 items-center px-1 text-[12px] font-medium leading-none text-[#9aa8a0]"
      >
        {{ $t('Unavailable') }}
      </span>

      <template v-else-if="active">
        <span class="flex shrink-0 items-center gap-1.5 px-1 text-[12px] font-medium leading-none text-[#0f9f6e] group-hover:hidden">
          <span class="h-1.5 w-1.5 rounded-full bg-[#0f9f6e] ring-2 ring-[#0f9f6e]/15" />
          {{ $t('InUse') }}
        </span>
        <button
          type="button"
          :data-testid="`wallpaper-stop-${item.guid}`"
          class="hidden h-7 shrink-0 items-center rounded-[3px] px-2 text-[12px] font-medium leading-none text-[#b8443b] transition-colors duration-150 hover:bg-[#fdf2f1] group-hover:inline-flex"
          @click.stop="emit('stop')"
        >
          {{ $t('Stop') }}
        </button>
      </template>

      <button
        v-else
        type="button"
        :data-testid="`wallpaper-apply-${item.guid}`"
        class="inline-flex h-7 shrink-0 items-center gap-1.5 rounded-[3px] px-2 text-[12px] font-medium leading-none text-[#0f9f6e] transition-colors duration-150 hover:bg-[#e9f5ee] hover:text-[#145c42]"
        @click.stop="emit('apply')"
      >
        <MonitorPlay
          class="h-[14px] w-[14px]"
          stroke-width="1.8"
        />
        {{ $t('Use') }}
      </button>
    </div>
  </div>
</template>
