<script setup lang="ts">
import { useToastStore } from '@/stores/toast'
import type { ToastKind } from '@/types/contract'

const toasts = useToastStore()

const accent: Record<ToastKind, string> = {
  success: 'border-l-[#0f9f6e]',
  info: 'border-l-[#8fb6a3]',
  warning: 'border-l-[#f59e0b]',
  error: 'border-l-[#ef4444]',
}

const dot: Record<ToastKind, string> = {
  success: 'bg-[#0f9f6e]',
  info: 'bg-[#8fb6a3]',
  warning: 'bg-amber-500',
  error: 'bg-red-500',
}
</script>

<template>
  <div class="pointer-events-none fixed right-4 top-14 z-50 flex w-72 flex-col gap-2">
    <TransitionGroup name="toast">
      <div
        v-for="toast in toasts.items"
        :key="toast.id"
        role="status"
        class="pointer-events-auto flex items-start gap-2.5 rounded-xl border border-l-[3px] border-[#e3ece6] bg-white/90 py-2.5 pl-3 pr-3.5 text-[12.5px] shadow-[0_12px_32px_-18px_rgba(15,159,110,0.45)] backdrop-blur-md"
        :class="accent[toast.kind] ?? accent.info"
      >
        <span
          class="mt-[7px] h-1.5 w-1.5 shrink-0 rounded-full"
          :class="dot[toast.kind] ?? dot.info"
        />
        <span class="leading-5 text-[#33463c]">{{ toast.message }}</span>
      </div>
    </TransitionGroup>
  </div>
</template>
