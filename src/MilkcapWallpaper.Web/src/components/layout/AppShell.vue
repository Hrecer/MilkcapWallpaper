<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { Minus, Square, X } from 'lucide-vue-next'
import NavRail from './NavRail.vue'
import ToastViewport from './ToastViewport.vue'
import WallpaperPreviewModal from '@/components/wallpaper/WallpaperPreviewModal.vue'
import { useShellStore } from '@/stores/shell'
import { useConnectionStore } from '@/stores/connection'
import { useSettingsStore } from '@/stores/settings'
import { useWallpaperStore } from '@/stores/wallpaper'
import { useHistoryStore } from '@/stores/history'
import type { PageTab, WallpaperKind } from '@/types/contract'

const route = useRoute()
const router = useRouter()
const shell = useShellStore()
const connection = useConnectionStore()
const settings = useSettingsStore()
const wallpaper = useWallpaperStore()
const history = useHistoryStore()

const showDebug = import.meta.env.DEV || new URLSearchParams(window.location.search).has('debug')

const page = computed<PageTab>(() => (route.name as PageTab) || 'wallpaper')
// 点击后先更新左侧导航指示，待宿主状态同步后再校正。
const pendingKind = ref<WallpaperKind | null>(null)
const activeKind = computed<WallpaperKind>(() => pendingKind.value ?? wallpaper.state.kind)

onMounted(() => {
  void connection.checkConnection()
  void settings.load().catch(() => {})
})

function selectPage(tab: PageTab) {
  if (route.name !== tab) void router.push({ name: tab })
}

function selectKind(kind: WallpaperKind) {
  if (wallpaper.state.kind !== kind) {
    pendingKind.value = kind
    void wallpaper.switchType(kind).finally(() => {
      if (pendingKind.value === kind) pendingKind.value = null
    })
  }
  if (route.name !== 'wallpaper') void router.push({ name: 'wallpaper' })
}

function requestClose() {
  void shell.closeHost()
}

function toggleMaximize() {
  void shell.toggleMaximizeHost()
}

function onChromeMouseDown(event: MouseEvent) {
  if (event.button !== 0) return
  if ((event.target as HTMLElement).closest('button, input, a')) return
  void shell.beginDragHost()
}
</script>

<template>
  <div class="app-canvas flex h-full w-full text-[#1c2a23]">
    <NavRail
      :page="page"
      :kind="activeKind"
      :disabled="wallpaper.busy || history.busy"
      @select-page="selectPage"
      @select-kind="selectKind"
      @mousedown="onChromeMouseDown"
    />

    <div class="flex min-w-0 flex-1 flex-col">
      <header
        class="flex h-[44px] shrink-0 select-none items-center justify-between pl-7"
        @mousedown="onChromeMouseDown"
      >
        <span
          v-if="showDebug"
          class="flex items-center gap-1.5 rounded-full bg-white/70 px-2.5 py-1 text-[11px] text-[#8a9a91] ring-1 ring-[#e1ebe4]"
        >
          <span
            class="h-1.5 w-1.5 rounded-full"
            :class="connection.connected ? 'bg-emerald-500' : 'bg-zinc-300'"
          />
          {{ connection.connected ? 'connected' : connection.lastError || 'connecting' }}
        </span>
        <span v-else />

        <div class="flex items-center gap-0.5 self-stretch">
          <button
            type="button"
            data-testid="window-minimize"
            class="flex h-full w-10 items-center justify-center text-[#71837a] transition-colors hover:bg-white/80 hover:text-[#1c2a23]"
            :title="$t('MinToTaskbar')"
            @click="shell.minimizeHost()"
          >
            <Minus
              class="h-[17px] w-[17px]"
              stroke-width="1.6"
            />
          </button>
          <button
            type="button"
            data-testid="window-maximize"
            class="flex h-full w-10 items-center justify-center text-[#71837a] transition-colors hover:bg-white/80 hover:text-[#1c2a23]"
            title="最大化 / 还原"
            @click="toggleMaximize"
          >
            <Square
              class="h-[13px] w-[13px]"
              stroke-width="1.7"
            />
          </button>
          <button
            type="button"
            data-testid="window-close"
            class="flex h-full w-10 items-center justify-center text-[#71837a] transition-colors hover:bg-[#fdeceb] hover:text-[#d1483f]"
            :title="$t('HideTray')"
            @click="requestClose"
          >
            <X
              class="h-[17px] w-[17px]"
              stroke-width="1.6"
            />
          </button>
        </div>
      </header>

      <main class="relative min-h-0 flex-1 overflow-hidden">
        <RouterView v-slot="{ Component, route: currentRoute }">
          <component
            :is="Component"
            :key="currentRoute.name"
            class="view-enter"
          />
        </RouterView>
      </main>
    </div>

    <ToastViewport />
    <WallpaperPreviewModal />
  </div>
</template>
