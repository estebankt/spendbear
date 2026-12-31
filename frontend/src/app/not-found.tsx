import Button from '@/components/ui/Button';
import StateMessage from '@/components/ui/StateMessage';

export default function NotFound() {
  return (
    <main data-density="compact" className="grid min-h-dvh place-items-center">
      <StateMessage
        kind="empty"
        title="This page does not exist"
        description="The link may be old or mistyped."
        action={<Button size="sm" href="/dashboard">Go to your dashboard</Button>}
      />
    </main>
  );
}
