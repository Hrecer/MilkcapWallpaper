<script setup lang="ts">
import { computed, onMounted, ref } from 'vue'
import { Loader2 } from 'lucide-vue-next'
import SettingsCard from '@/components/settings/SettingsCard.vue'
import SettingsRow from '@/components/settings/SettingsRow.vue'
import Switch from '@/components/ui/Switch.vue'
import { api } from '@/api'
import { useSettingsStore } from '@/stores/settings'
import type { GeneralSettingsDto } from '@/types/contract'

const settings = useSettingsStore()
const pageReady = ref(false)

const cacheText = computed(() => {
  const bytes = settings.cacheSize
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / 1024 / 1024).toFixed(1)} MB`
})

async function loadSettings() {
  try {
    await settings.load()
  } catch {
    // 读取失败时仍渲染页面内容，避免停留在加载态。
  } finally {
    pageReady.value = true
  }
}

onMounted(() => {
  void loadSettings()
})

function setGeneral<K extends keyof GeneralSettingsDto>(field: K, value: GeneralSettingsDto[K]) {
  void settings.setGeneralField(field, value)
}

async function setWallpaperStart(value: boolean) {
  await api.config.setAutoSetWallpaperOnStart(value)
  settings.autoUseWallpaper = value
}
</script>

<template>
  <div class="flex h-full min-h-0 flex-col overflow-hidden">
    <div
      v-if="!pageReady"
      data-testid="settings-loading"
      class="min-h-0 flex-1 overflow-y-auto px-8 py-6 [scrollbar-gutter:stable_both-edges]"
    >
      <div class="mx-auto w-full max-w-[880px] space-y-5">
        <div class="skeleton-shimmer h-[132px] rounded-2xl border border-[#e3ede7] bg-white/70" />
        <div class="skeleton-shimmer h-[248px] rounded-2xl border border-[#e3ede7] bg-white/70" />
        <div class="skeleton-shimmer h-[248px] rounded-2xl border border-[#e3ede7] bg-white/70" />
      </div>
    </div>

    <div
      v-else
      class="min-h-0 flex-1 overflow-y-auto px-8 py-6 [scrollbar-gutter:stable_both-edges]"
    >
      <div class="mx-auto w-full max-w-[880px] space-y-5">
        <SettingsCard :title="$t('CommonSetting')">
          <SettingsRow :label="$t('SelfStart')">
            <Switch
              :model-value="settings.autoStart"
              @update:model-value="settings.setAutoStart"
            />
          </SettingsRow>
          <SettingsRow v-if="settings.autoStart" :label="$t('StartWithoutOpenMain')">
            <Switch
              :model-value="settings.general.startWithoutOpenMain"
              @update:model-value="setGeneral('startWithoutOpenMain', $event)"
            />
          </SettingsRow>
        </SettingsCard>

        <SettingsCard :title="$t('GeneralSetting')">
          <SettingsRow :label="$t('AutoUseWallpaper')">
            <Switch
              :model-value="settings.autoUseWallpaper"
              @update:model-value="setWallpaperStart"
            />
          </SettingsRow>
          <SettingsRow
            :label="$t('WallpaperDirectory')"
            :description="settings.pack.path ? `${settings.pack.path}${settings.pack.isValid ? '' : ` · ${$t('PackInvalid')}`}` : $t('PackNotSet')"
          >
            <button
              type="button"
              class="flex items-center gap-2 rounded-xl border border-[#dbe7df] bg-[#f8fbf9] px-4 py-2 text-[13px] text-[#41544a] transition-colors hover:border-[#0f9f6e] hover:text-[#0f9f6e] disabled:opacity-40"
              :disabled="settings.packBusy"
              @click="settings.choosePack()"
            >
              <Loader2
                v-if="settings.packBusy"
                class="h-3.5 w-3.5 animate-spin"
              />
              {{ settings.packBusy ? $t('PackSelecting') : $t('ChooseFolder') }}
            </button>
          </SettingsRow>
          <SettingsRow
            :label="$t('WallpaperCache')"
            :description="`${cacheText} · ${$t('CacheAndLogsHint')}`"
          >
            <button
              type="button"
              class="flex items-center gap-2 rounded-xl border border-[#dbe7df] bg-[#f8fbf9] px-4 py-2 text-[13px] text-[#41544a] transition-colors hover:border-[#0f9f6e] hover:text-[#0f9f6e] disabled:opacity-40"
              :disabled="settings.clearing"
              @click="settings.clearCache()"
            >
              <Loader2
                v-if="settings.clearing"
                class="h-3.5 w-3.5 animate-spin"
              />
              {{ settings.clearing ? $t('CleaningUp') : $t('CleanCache') }}
            </button>
          </SettingsRow>
        </SettingsCard>

        <SettingsCard :title="$t('DynamicPaperSetting')">
          <SettingsRow :label="$t('FullScreenStopPlay')">
            <Switch
              :model-value="settings.dynamic.autoPauseWhenFullScreen"
              @update:model-value="settings.setDynamic('autoPauseWhenFullScreen', $event)"
            />
          </SettingsRow>
          <SettingsRow :label="$t('MaxSizeStopPlay')">
            <Switch
              :model-value="settings.dynamic.autoPauseWhenMaximized"
              @update:model-value="settings.setDynamic('autoPauseWhenMaximized', $event)"
            />
          </SettingsRow>
          <SettingsRow :label="$t('DynamicWallpaperAutoSleep')">
            <Switch
              :model-value="settings.dynamic.enableAutoSleep"
              @update:model-value="settings.setDynamic('enableAutoSleep', $event)"
            />
          </SettingsRow>
        </SettingsCard>
      </div>
    </div>
  </div>
</template>
