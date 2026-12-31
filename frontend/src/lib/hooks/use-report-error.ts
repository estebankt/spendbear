import { useEffect } from 'react';
import { reportError } from '@/lib/api/client';

/** Tells us about a crash that a customer sees. */
export function useReportError(error: Error) {
  useEffect(() => reportError(error), [error]);
}
