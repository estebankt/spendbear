import Button from '@/components/ui/Button';

export default function ClosingCall() {
  return (
    <section className="border-t">
      <div className="mx-auto flex max-w-7xl flex-wrap items-end justify-between gap-8 px-gutter py-section">
        <h2 className="max-w-2xl text-balance text-[clamp(2.25rem,6vw,4rem)] font-semibold leading-none tracking-[-0.04em] text-ink">
          Start with this month.
        </h2>
        <Button href="/auth/login" size="lg">
          Create an account
        </Button>
      </div>
    </section>
  );
}
