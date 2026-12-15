import { queryOptions } from '@tanstack/vue-query'
import { AccessClient } from '@/client'

export const businessProcessesQueries = {
  list: () =>
    queryOptions({
      queryKey: ['admin', 'businessProcesses'],
      queryFn: async ({ signal }) => (await AccessClient.listBusinessProcesses({ signal })).data,
      // They are written with the code: they change with a deploy, not while the page is open.
      staleTime: Infinity,
    }),
}
