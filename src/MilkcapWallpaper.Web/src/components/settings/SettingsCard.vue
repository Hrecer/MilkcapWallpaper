<script setup lang="ts">
defineProps<{ title: string; description?: string }>()
</script>

<template>
  <section
    class="overflow-hidden rounded-2xl border border-[#e3ede7] bg-white/95 shadow-[0_1px_2px_rgba(28,42,35,0.035),0_16px_36px_-28px_rgba(28,42,35,0.22)] backdrop-blur-sm"
  >
    <header class="flex items-start justify-between gap-6 border-b border-[#edf4ef] px-7 py-5">
      <div class="min-w-0">
        <h2 class="text-[17px] font-semibold tracking-tight text-[#1c2a23]">
          {{ title }}
        </h2>
        <p
          v-if="description"
          class="mt-1 text-[13px] leading-6 text-[#7b8a81]"
        >
          {{ description }}
        </p>
      </div>
      <slot name="action" />
    </header>
    <div class="divide-y divide-[#eff5f1] px-7">
      <slot />
    </div>
  </section>
</template>
