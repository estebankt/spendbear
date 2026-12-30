const INCLUDED = [
  'Unlimited transactions',
  'PDF statement imports',
  'Budgets and warnings',
  'Monthly analytics',
  'Categories',
];

export default function PricingSection() {
  return (
    <div className="grid gap-x-8 gap-y-10 lg:grid-cols-12">
      <div className="lg:col-span-6">
        <p className="text-[clamp(4.5rem,12vw,8rem)] font-semibold leading-none tracking-[-0.05em] text-ink">$0</p>
        <p className="mt-6 max-w-md text-pretty leading-relaxed text-muted">
          There may be a paid tier one day. If that happens, existing users will be grandfathered in generously.
        </p>
      </div>
      <div className="lg:col-span-6">
        <ul className="divide-y border-y text-ink">
          {INCLUDED.map((item) => (
            <li key={item} className="py-3">{item}</li>
          ))}
        </ul>
        <div className="mt-6 flex flex-wrap items-center justify-between gap-4">
          <p className="max-w-xs text-sm text-muted">If SpendBear helps you, a coffee goes toward keeping it running.</p>
          <a
            href="https://www.buymeacoffee.com/iamguillenm"
            target="_blank"
            rel="noopener noreferrer"
            className="text-sm font-medium text-accent hover:underline"
          >
            Buy me a coffee
          </a>
        </div>
      </div>
    </div>
  );
}
