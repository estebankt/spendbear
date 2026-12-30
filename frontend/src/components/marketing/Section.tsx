interface SectionProps {
  id: string;
  index: string;
  name: string;
  title: string;
  intro?: string;
  children: React.ReactNode;
}

/** A numbered landing section: index on the left, statement and content on the right. */
export default function Section({ id, index, name, title, intro, children }: SectionProps) {
  return (
    <section id={id} aria-labelledby={`${id}-title`} className="scroll-mt-14 border-t">
      <div className="mx-auto max-w-7xl px-gutter py-section">
        <div className="grid gap-x-8 gap-y-5 lg:grid-cols-12">
          <p className="flex gap-3 text-sm text-muted lg:col-span-3 lg:pt-2.5">
            <span className="font-mono text-accent">{index}</span>
            {name}
          </p>
          <div className="lg:col-span-9">
            <h2
              id={`${id}-title`}
              className="max-w-3xl text-balance text-[clamp(1.75rem,4vw,2.75rem)] font-semibold leading-[1.1] tracking-[-0.03em] text-ink"
            >
              {title}
            </h2>
            {intro && <p className="mt-5 max-w-2xl text-pretty text-[17px] leading-relaxed text-muted">{intro}</p>}
          </div>
        </div>
        <div className="mt-10 lg:mt-14">{children}</div>
      </div>
    </section>
  );
}
