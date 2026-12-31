import type { QueryClient } from '@tanstack/react-query';

/**
 * Reloads everything that depends on transactions. The API updates budgets, totals and alerts a
 * moment after it answers, so this asks again a little later.
 */
export function refreshMoney(queryClient: QueryClient) {
  const refresh = () => {
    for (const key of ['transactions', 'analytics', 'budgets', 'notifications']) {
      queryClient.invalidateQueries({ queryKey: [key] });
    }
  };
  refresh();
  setTimeout(refresh, 2000);
  setTimeout(refresh, 6000);
}
