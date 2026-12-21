<script setup lang="ts">
import { PictureInPicture2 } from '@lucide/vue'
</script>

<template>
  <header class="flex items-center gap-3">
    <div class="rounded-xl bg-violet-600 p-3">
      <PictureInPicture2 :size="24" />
    </div>

    <div>
      <h1 class="text-xl font-bold">
        FloatVideo
      </h1>

      <p class="text-xs text-zinc-400">
        Free Edition
      </p>
    </div>
  </header>
</template>
