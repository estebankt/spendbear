export default function AboutSection() {
  return (
    <div className="grid gap-x-8 lg:grid-cols-12">
      <div className="max-w-2xl space-y-5 text-pretty text-[17px] leading-relaxed text-muted lg:col-span-9 lg:col-start-4">
        <p>
          SpendBear started as a personal frustration. Every finance app I tried was either bloated with features I
          never used, locked behind a paywall, or wanted to connect my bank account to a third party I barely trusted.
        </p>
        <p>
          So I built the tool I actually wanted: a clean place to log what I spend and understand where my money goes.
          It&apos;s a solo project, built and maintained with care. If it helps you, that&apos;s the whole point.
        </p>
      </div>
    </div>
  );
}
