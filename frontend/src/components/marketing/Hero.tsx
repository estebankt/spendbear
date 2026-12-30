import Button from '@/components/ui/Button';

export default function Hero() {
  return (
    <section className="mx-auto max-w-7xl px-gutter pb-14 pt-16 lg:pb-20 lg:pt-28">
      <h1 className="max-w-5xl text-balance text-[clamp(2.75rem,8vw,5.5rem)] font-semibold leading-[0.98] tracking-[-0.045em] text-ink">
        Know where your money went.
      </h1>
      <div className="mt-8 grid items-end gap-x-8 gap-y-8 lg:mt-12 lg:grid-cols-12">
        <p className="max-w-xl text-pretty text-lg leading-relaxed text-muted lg:col-span-7">
          SpendBear is an expense tracker. Log what you spend, or import a PDF bank statement.
          Set limits, and see each month broken down by category.
        </p>
        <div className="flex flex-wrap items-center gap-x-5 gap-y-3 lg:col-span-5 lg:justify-end">
          <Button href="/auth/login" size="lg">
            Start tracking
          </Button>
          <span className="text-sm text-muted">Free. No credit card.</span>
        </div>
      </div>
    </section>
  );
}
