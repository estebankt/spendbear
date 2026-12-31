'use client';

import { useReportError } from '@/lib/hooks/use-report-error';

/** The last resort, for when the root layout itself fails. So it uses none of our components. */
export default function GlobalError({ error, reset }: { error: Error; reset: () => void }) {
  useReportError(error);

  return (
    <html lang="en">
      <body style={{ fontFamily: 'system-ui, sans-serif', padding: '4rem 1rem', textAlign: 'center' }}>
        <h1 style={{ fontSize: '1rem' }}>Something went wrong</h1>
        <p>Your data is safe. Try again in a moment.</p>
        <button type="button" onClick={reset}>Try again</button>
      </body>
    </html>
  );
}
