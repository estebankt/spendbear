'use client';

import Button from '@/components/ui/Button';
import StateMessage from '@/components/ui/StateMessage';
import { useReportError } from '@/lib/hooks/use-report-error';

export default function RootError({ error, reset }: { error: Error; reset: () => void }) {
  useReportError(error);

  return (
    <main data-density="compact" className="grid min-h-dvh place-items-center">
      <StateMessage
        kind="error"
        title="Something went wrong"
        description="Your data is safe. Try again in a moment."
        action={<Button variant="secondary" size="sm" onClick={reset}>Try again</Button>}
      />
    </main>
  );
}
