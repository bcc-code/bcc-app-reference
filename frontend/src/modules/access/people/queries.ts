import { queryOptions, useMutation, useQueryClient } from '@tanstack/vue-query'
import { AccessClient } from '@/client'

export const peopleQueries = {
  /** Every query of the people list, to invalidate after a grant or a revoke. */
  allPeople: () => ['admin', 'people'] as const,
  people: (search: string) =>
    queryOptions({
      queryKey: [...peopleQueries.allPeople(), search],
      queryFn: async ({ signal }) =>
        (await AccessClient.listPeople({ query: search ? { search } : undefined, signal })).data.people,
    }),
}

/** Both are set-state calls, so there is no version to send; the list is refreshed whatever the outcome. */
export function useGrantAdmin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (personId: string) => AccessClient.grantAdmin({ path: { personId } }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: peopleQueries.allPeople() }),
  })
}

export function useRevokeAdmin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (personId: string) => AccessClient.revokeAdmin({ path: { personId } }),
    onSettled: () => queryClient.invalidateQueries({ queryKey: peopleQueries.allPeople() }),
  })
}
