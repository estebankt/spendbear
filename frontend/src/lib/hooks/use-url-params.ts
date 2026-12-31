import { useCallback } from 'react';
import { useSearchParams } from 'next/navigation';

/** Filters kept in the address, so a reload, the back button and a shared link keep them. */
export function useUrlParams() {
  const params = useSearchParams();

  /** Null removes a parameter. */
  const setParams = useCallback(
    (changes: Record<string, string | null>) => {
      // From the address itself, which changes at once. `params` follows a moment later, so a second
      // quick change would undo the first.
      const next = new URLSearchParams(window.location.search);
      for (const [name, value] of Object.entries(changes)) {
        if (value === null) next.delete(name);
        else next.set(name, value);
      }
      const query = next.toString();
      // Next.js updates useSearchParams after this
      window.history.replaceState(null, '', query ? `?${query}` : window.location.pathname);
    },
    []
  );

  return [params, setParams] as const;
}
