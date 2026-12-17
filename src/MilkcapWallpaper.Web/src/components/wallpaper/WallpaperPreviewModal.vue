<script setup lang="ts">
import { computed, onBeforeUnmount, watch } from 'vue'
import { ImageOff, LoaderCircle, MonitorPlay, X } from 'lucide-vue-next'
import { usePreviewStore } from '@/stores/preview'

const preview = usePreviewStore()

const canApply = computed(() => !preview.loading && !preview.error && Boolean(preview.media?.hasMedia))
const imageUrl = computed(() => preview.media?.previewUrl || preview.media?.mediaUrl || '')
const showVideo = computed(() => preview.media?.kind === 'dynamic' && Boolean(preview.media?.mediaUrl))

function onKeydown(event: KeyboardEvent) {
  if (event.key === 'Escape' && preview.visible) {
    event.stopPropagation()
    preview.close()
  }
}

watch(
  () => preview.visible,
  (visible) => {
    if (visible) window.addEventListener('keydown', onKeydown, true)
    else window.removeEventListener('keydown', onKeydown, true)
  },
)

onBeforeUnmount(() => window.removeEventListener('keydown', onKeydown, true))
</script>

<template>
  <Teleport to="body">
    <Transition name="preview">
      <div
        v-if="preview.visible"
        class="fixed inset-0 z-40 flex items-center justify-center bg-[#0b1f14]/55 p-6 backdrop-blur-[2px]"
        role="dialog"
        aria-modal="true"
        :aria-label="preview.media?.name || $t('Preview')"
        @click.self="preview.close()"
      >
        <div class="flex max-h-full w-full max-w-5xl flex-col overflow-hidden rounded-xl bg-white shadow-[0_24px_70px_-24px_rgba(4,32,18,0.55)] ring-1 ring-[#d7e9de]">
          <div class="flex h-12 shrink-0 items-center justify-between border-b border-[#e7efe9] px-5">
            <div class="flex min-w-0 items-center gap-2.5">
              <span class="truncate text-[14px] font-semibold text-[#17261d]">{{ preview.media?.name || $t('Preview') }}</span>
              <span
                v-if="preview.media"
                class="shrink-0 rounded-full bg-[#e9f5ee] px-2 py-0.5 text-[11px] font-medium text-[#0f9f6e]"
              >
                {{ $t(preview.media.kind === 'dynamic' ? 'Dynamic' : 'Static') }}
              </span>
            </div>
            <button
              type="button"
              data-testid="preview-close"
              class="grid h-8 w-8 shrink-0 place-items-center rounded-md text-[#71837a] transition-colors hover:bg-[#f2f7f4] hover:text-[#17261d]"
              :aria-label="$t('Close')"
              @click="preview.close()"
            >
              <X class="h-4 w-4" stroke-width="1.8" />
            </button>
          </div>

          <div class="flex min-h-0 flex-1 items-center justify-center bg-[#eef4f0] p-4">
            <div
              v-if="preview.loading"
              class="flex flex-col items-center gap-3 py-16 text-[#7c9b8a]"
            >
              <LoaderCircle class="h-7 w-7 animate-spin" stroke-width="1.6" />
              <span class="text-[12.5px]">{{ $t('PreviewLoading') }}</span>
            </div>

            <div
              v-else-if="preview.error || !preview.media"
              class="flex flex-col items-center gap-3 py-16 text-[#8a9a91]"
            >
              <ImageOff class="h-7 w-7" stroke-width="1.5" />
              <span class="text-[12.5px]">{{ preview.error || $t('PreviewUnavailable') }}</span>
            </div>

            <video
              v-else-if="showVideo"
              :src="preview.media.mediaUrl!"
              :poster="imageUrl"
              class="max-h-[62vh] w-full rounded-md object-contain"
              controls
              autoplay
              loop
              muted
              playsinline
            />
            <img
              v-else-if="imageUrl"
              :src="imageUrl"
              :alt="preview.media!.name"
              class="max-h-[62vh] w-full rounded-md object-contain"
              draggable="false"
            />
            <div
              v-else
              class="flex flex-col items-center gap-3 py-16 text-[#8a9a91]"
            >
              <ImageOff class="h-7 w-7" stroke-width="1.5" />
              <span class="text-[12.5px]">{{ $t('PreviewUnavailable') }}</span>
            </div>
          </div>

          <div class="flex h-16 shrink-0 items-center justify-between gap-4 border-t border-[#e7efe9] bg-white px-5">
            <p class="truncate text-[12px] text-[#8a9a91]">{{ $t('PreviewHint') }}</p>
            <div class="flex shrink-0 items-center gap-2">
              <button
                type="button"
                data-testid="preview-cancel"
                class="h-9 rounded-md px-4 text-[12.5px] font-medium text-[#52665b] transition-colors hover:bg-[#f2f7f4]"
                @click="preview.close()"
              >
                {{ $t('Close') }}
              </button>
              <button
                type="button"
                data-testid="preview-apply"
                :disabled="!canApply"
                class="inline-flex h-9 items-center gap-1.5 rounded-md bg-[#0f9f6e] px-4 text-[12.5px] font-medium text-white transition-colors hover:bg-[#0d8f63] disabled:cursor-not-allowed disabled:opacity-40 disabled:hover:bg-[#0f9f6e]"
                @click="preview.apply()"
              >
                <LoaderCircle
                  v-if="preview.applying"
                  class="h-3.5 w-3.5 animate-spin"
                  stroke-width="2"
                />
                <MonitorPlay
                  v-else
                  class="h-3.5 w-3.5"
                  stroke-width="1.8"
                />
                {{ $t('PreviewApply') }}
              </button>
            </div>
          </div>
        </div>
      </div>
    </Transition>
  </Teleport>
</template>
