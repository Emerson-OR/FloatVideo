<script setup lang="ts">
const logoUrl =
  `${import.meta.env.BASE_URL}icons/icon-48.png`
</script>

<template>
  <header class="flex items-center gap-3">

    <img
      :src="logoUrl"
      alt=""
      width="46"
      height="46"
      class="shrink-0 rounded-xl"
    />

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
