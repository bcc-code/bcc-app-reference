<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, useId, useTemplateRef } from 'vue'
import { useI18n } from 'vue-i18n'
import type { BusinessProcessItem } from '@/client'
import { place, words } from './chart'

/**
 * A business process as a diagram, drawn from its Event Model: a lane per module whose code takes a step (its domain), a
 * box per step with the role that takes it, and an arrow per link between steps, named by the message that passes. Everything sits on a grid;
 * a box grows with its text around its middle, where the arrows meet it, and the rows grow to the tallest box. The table under it says the same in words, so to a screen
 * reader the diagram is one image with a name.
 */
const { process } = defineProps<{ process: BusinessProcessItem }>()
const { t } = useI18n()

// In pixels: the column with the lanes' names, a column and a row of steps, and a box in them (its least height).
const LANE = 144
const COLUMN = 256
const BOX = { width: 160, height: 64 }
// A row is the tallest box and room above and below it for the arrows' labels.
const SPACE = 48
const tallest = ref(BOX.height)
const ROW = computed(() => tallest.value + SPACE)
const GAP = COLUMN - BOX.width
// An arrow between rows turns this far after the box it leaves, so the rest of the gap is its own, for its label.
const TURN = 8

const layout = computed(() => place(process))
const size = computed(() => ({ width: LANE + layout.value.columns * COLUMN, height: layout.value.rows * ROW.value }))
const boxes = computed(() =>
  layout.value.steps.map((step) => {
    const lane = layout.value.lanes.find((l) => l.name === step.lane)!
    const middle = (lane.top + step.row) * ROW.value + ROW.value / 2
    return { ...step, x: LANE + step.column * COLUMN + GAP / 2, middle }
  }),
)
// Out of a box's right side and into the next one's left; between rows it turns just after the box it leaves.
const arrows = computed(() =>
  process.links.flatMap((link) => {
    const from = boxes.value.find((b) => b.name === link.from)
    const to = boxes.value.find((b) => b.name === link.to)
    if (!from || !to) return []
    const turn = from.x + BOX.width + TURN
    return [
      {
        key: `${link.from} ${link.to} ${link.via}`,
        path: `M ${from.x + BOX.width} ${from.middle} H ${turn} V ${to.middle} H ${to.x}`,
        label: words(link.via),
        // Above the last stretch into the step it goes to, which no other arrow shares, and clear of the boxes.
        at: { x: to.x - (GAP - TURN) / 2, y: to.middle - 4 },
      },
    ]
  }),
)
const boxElements = useTemplateRef<HTMLElement[]>('box')
let observer: ResizeObserver | undefined
onMounted(() => {
  observer = new ResizeObserver(() => {
    tallest.value = Math.max(BOX.height, ...(boxElements.value ?? []).map((box) => box.offsetHeight))
  })
  for (const box of boxElements.value ?? []) observer.observe(box)
})
onBeforeUnmount(() => observer?.disconnect())
const arrowhead = useId()
const px = (n: number) => `${n}px`
</script>

<template>
  <div class="overflow-x-auto">
    <div
      class="relative rounded border border-default"
      :style="{ width: px(size.width), height: px(size.height) }"
      role="img"
      :aria-label="t('businessProcesses.diagram', { name: process.name })"
      data-testid="diagram"
    >
      <div
        v-for="lane in layout.lanes"
        :key="lane.name"
        class="absolute inset-x-0 flex border-b border-default last:border-b-0"
        :style="{ top: px(lane.top * ROW), height: px(lane.rows * ROW) }"
        data-testid="lane"
      >
        <div class="flex w-36 flex-col justify-center border-r border-default px-3">
          <span class="body-sm font-semibold">{{ lane.name }}</span>
          <span class="text-xs text-subtle">{{ t('businessProcesses.module') }}</span>
        </div>
      </div>
      <svg class="absolute inset-0 text-subtle" :width="size.width" :height="size.height">
        <defs>
          <marker :id="arrowhead" viewBox="0 0 10 10" refX="10" refY="5" markerWidth="8" markerHeight="8" orient="auto">
            <path d="M 0 0 L 10 5 L 0 10 z" fill="currentColor" />
          </marker>
        </defs>
        <path
          v-for="arrow in arrows"
          :key="arrow.key"
          :d="arrow.path"
          fill="none"
          stroke="currentColor"
          stroke-width="1.5"
          :marker-end="`url(#${arrowhead})`"
        />
      </svg>
      <div
        v-for="box in boxes"
        :key="box.name"
        ref="box"
        class="absolute flex -translate-y-1/2 flex-col items-center justify-center rounded-lg border-2 border-brand-700 bg-elevation-surface-raised-default px-3 py-2 text-center body-sm"
        :style="{ left: px(box.x), top: px(box.middle), width: px(BOX.width), minHeight: px(BOX.height) }"
        data-testid="step"
      >
        <span>{{ box.trigger ?? words(box.name) }}</span>
        <span class="text-xs text-subtle">{{ box.actor ?? t('businessProcesses.system') }}</span>
      </div>
      <span
        v-for="arrow in arrows"
        :key="arrow.key"
        class="absolute -translate-x-1/2 -translate-y-full text-center text-xs wrap-break-word text-subtle"
        :style="{ left: px(arrow.at.x), top: px(arrow.at.y), width: px(GAP - TURN - 8) }"
      >
        {{ arrow.label }}
      </span>
    </div>
  </div>
</template>
