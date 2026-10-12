import { useQueryClient } from '@tanstack/react-query'

// A sport is shown almost everywhere: its name in fixtures, the dashboard, the catalog and every filter, and its
// deletion cascades to its leagues, seasons and fixtures. So every query is invalidated – only the active ones are
// refetched right away, the others when they are shown again.
export const useInvalidateSportQueries = () => {
  const queryClient = useQueryClient()

  return () => queryClient.invalidateQueries()
}
