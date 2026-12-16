<script setup lang="ts">
import { useQuery } from '@tanstack/vue-query'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import type { StepItem } from '@/client'
import ProblemMessage from '@/components/ProblemMessage.vue'
import BusinessProcessChart from './BusinessProcessChart.vue'
import { words } from './chart'
import { businessProcessesQueries } from './queries'

const { id } = defineProps<{ id: string }>()
const { t } = useI18n()
// One list holds every business process with its steps: it is small, and the overview has it loaded already.
const { data, error, isPending } = useQuery(businessProcessesQueries.list())
const process = computed(() => data.value?.businessProcesses.find((p) => p.id === id))

// A step's rules, each with its examples, then the examples that claim no rule, all shown the same way.
function groups(step: StepItem) {
  return step.examples.length > 0
    ? [...step.rules, { text: t('businessProcesses.examples'), examples: step.examples }]
    : step.rules
}
</script>

<!-- A business process is the Event Model's chapter, in the words of the code (English): only the page's own words are translated. -->
<template>
  <section class="flex max-w-6xl flex-col gap-4">
    <RouterLink to="/processes" class="self-start body-sm">{{ t('businessProcesses.back') }}</RouterLink>
    <p v-if="isPending" role="status">{{ t('common.loading') }}</p>
    <ProblemMessage :error="error" />
    <p v-if="data && !process" class="m-0">{{ t('businessProcesses.notFound') }}</p>
    <template v-else-if="process">
      <h1 id="process" class="m-0 heading-xl">{{ process.name }}</h1>
      <p class="m-0 text-subtle">
        {{ t('businessProcesses.ownerAndVersion', { owner: process.owner, version: process.version }) }}
      </p>
      <BusinessProcessChart :process="process" />
      <div class="overflow-x-auto">
        <table class="w-full border-collapse text-left align-top" aria-labelledby="process" data-testid="steps">
          <thead>
            <tr class="border-b border-default">
              <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.step') }}</th>
              <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.by') }}</th>
              <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.rules') }}</th>
              <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.code') }}</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="step in process.steps" :key="step.name" class="border-b border-default align-top">
              <th scope="row" class="p-2 font-semibold">
                {{ step.trigger ?? words(step.name) }}
                <span v-if="step.screen" class="block body-sm font-normal text-subtle">{{
                  t('businessProcesses.screen', { screen: step.screen })
                }}</span>
              </th>
              <td class="p-2">{{ step.actor ?? t('businessProcesses.system') }}</td>
              <td class="p-2">
                <ul class="m-0 flex list-none flex-col gap-2 p-0">
                  <li v-for="group in groups(step)" :key="group.text">
                    {{ group.text }}
                    <ul class="list-disc pl-5 body-sm text-subtle">
                      <li v-for="example in group.examples" :key="example.name">
                        {{ example.name }}
                        <span v-for="(line, i) in example.steps" :key="i" class="block">
                          <span class="font-semibold">{{ line.split(' ')[0] }}</span> {{ line.slice(line.indexOf(' ') + 1) }}
                        </span>
                      </li>
                    </ul>
                  </li>
                </ul>
              </td>
              <td class="p-2">
                <code v-if="step.code">{{ step.code }}</code>
                <span v-if="step.publishes.length > 0" class="block body-sm text-subtle">{{
                  t('businessProcesses.publishes', { messages: step.publishes.join(', ') })
                }}</span>
              </td>
            </tr>
          </tbody>
        </table>
      </div>
    </template>
  </section>
</template>
