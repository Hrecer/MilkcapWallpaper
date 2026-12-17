<script setup lang="ts">
defineProps<{ label: string; description?: string }>()
</script>

<template>
  <div
    class="flex items-center justify-between gap-8 py-4"
    :data-testid="`row-${label}`"
  >
    <div class="min-w-0">
      <p class="text-[15px] font-medium text-[#24352c]">
        {{ label }}
      </p>
      <p
        v-if="description"
        class="mt-1 text-[13px] leading-5 break-all text-[#7b8a81]"
      >
        {{ description }}
      </p>
    </div>
    <div class="shrink-0">
      <slot />
    </div>
  </div>
</template>
