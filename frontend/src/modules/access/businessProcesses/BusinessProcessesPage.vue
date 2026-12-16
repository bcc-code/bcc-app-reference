<script setup lang="ts">
import { useQuery } from '@tanstack/vue-query'
import { computed } from 'vue'
import { useI18n } from 'vue-i18n'
import ProblemMessage from '@/components/ProblemMessage.vue'
import { businessProcessesQueries } from './queries'

const { t } = useI18n()
const { data, error, isPending } = useQuery(businessProcessesQueries.list())
// The owning module is the module of the step that starts it (the business-processes skill), which the API lists first.
const rows = computed(() =>
  (data.value?.businessProcesses ?? [])
    .map((process) => ({ ...process, module: process.steps[0]?.module ?? '' }))
    .toSorted((a, b) => a.module.localeCompare(b.module)),
)
</script>

<template>
  <section class="flex max-w-6xl flex-col gap-4">
    <h1 id="business-processes" class="m-0 heading-xl">{{ t('businessProcesses.heading') }}</h1>
    <p class="m-0 text-subtle">{{ t('businessProcesses.intro') }}</p>
    <p v-if="isPending" role="status">{{ t('common.loading') }}</p>
    <ProblemMessage :error="error" />
    <p v-if="data && rows.length === 0" class="m-0">{{ t('businessProcesses.empty') }}</p>
    <div v-else-if="data" class="overflow-x-auto">
      <table class="w-full border-collapse text-left" aria-labelledby="business-processes" data-testid="business-processes">
        <thead>
          <tr class="border-b border-default">
            <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.module') }}</th>
            <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.name') }}</th>
            <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.owner') }}</th>
            <th scope="col" class="p-2 label-md">{{ t('businessProcesses.columns.version') }}</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="process in rows" :key="process.id" class="border-b border-default">
            <td class="p-2">{{ process.module }}</td>
            <th scope="row" class="p-2 font-normal">
              <RouterLink :to="`/processes/${process.id}`">{{ process.name }}</RouterLink>
            </th>
            <td class="p-2">{{ process.owner }}</td>
            <td class="p-2">
              <code>{{ process.version }}</code>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </section>
</template>
