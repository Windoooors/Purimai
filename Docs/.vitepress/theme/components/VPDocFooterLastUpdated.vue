<script setup lang="ts">
import { useData } from 'vitepress'
import { computed, onMounted, shallowRef, useTemplateRef, watchEffect } from 'vue'

const { theme, page, lang: pageLang } = useData()
const timeRef = useTemplateRef<HTMLTimeElement>('timeRef')

const date = computed(() => new Date(page.value.lastUpdated!))
const isoDatetime = computed(() => date.value.toISOString())
const datetime = shallowRef(
  new Intl.DateTimeFormat('zh-CN', {
    dateStyle: 'medium',
    timeZone: 'Asia/Shanghai'
  }).format(date.value)
)

onMounted(() => {
  watchEffect(() => {
    const lang = theme.value.lastUpdated?.formatOptions?.forceLocale
      ? pageLang.value
      : navigator.language || pageLang.value
    datetime.value = new Intl.DateTimeFormat(
      lang,
      theme.value.lastUpdated?.formatOptions ?? {
        dateStyle: 'medium',
        timeStyle: 'medium'
      }
    ).format(date.value)
    if (lang && pageLang.value !== lang) {
      timeRef.value?.setAttribute('lang', lang)
    } else {
      timeRef.value?.removeAttribute('lang')
    }
  })
})
</script>

<template>
  <p class="VPLastUpdated">
    <bdi>{{ theme.lastUpdated?.text || 'Last updated' }}:</bdi>
    <time ref="timeRef" dir="auto" :datetime="isoDatetime" data-allow-mismatch="text">{{
      datetime
    }}</time>
  </p>
</template>

<style scoped>
.VPLastUpdated {
  line-height: 1.7142857;
  font-size: 0.875rem;
  font-weight: 500;
  color: var(--vp-c-text-2);
}

@media (min-width: 40rem) {
  .VPLastUpdated {
    line-height: 2.2857143;
    font-size: 0.875rem;
    font-weight: 500;
  }
}
</style>
