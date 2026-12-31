'use client';

import Button from '@/components/ui/Button';
import StateMessage from '@/components/ui/StateMessage';

export default function RootError({ reset }: { error: Error; reset: () => void }) {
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
