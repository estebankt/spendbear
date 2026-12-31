'use client';

import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import StateMessage from '@/components/ui/StateMessage';
import { useReportError } from '@/lib/hooks/use-report-error';

/** Shown inside the layout, so the customer can still go to another page. */
export default function DashboardError({ error, reset }: { error: Error; reset: () => void }) {
  useReportError(error);

  return (
    <Card className="mx-auto max-w-3xl">
      <StateMessage
        kind="error"
        title="This page stopped working"
        description="Your data is safe. Try again, or open another page."
        action={<Button variant="secondary" size="sm" onClick={reset}>Try again</Button>}
      />
    </Card>
  );
}
