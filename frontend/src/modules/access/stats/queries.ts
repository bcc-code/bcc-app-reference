import { queryOptions } from '@tanstack/vue-query'
import { AccessClient } from '@/client'

export const statsQueries = {
  stats: () =>
    queryOptions({
      queryKey: ['admin', 'stats'],
      queryFn: async ({ signal }) => (await AccessClient.getStats({ signal })).data,
    }),
}
