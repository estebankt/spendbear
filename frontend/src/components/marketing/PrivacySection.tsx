const FACTS = [
  {
    title: 'No bank connection',
    description: 'SpendBear never asks for your bank login. It only knows the transactions you type in or import.',
  },
  {
    title: 'No ads, no selling data',
    description: 'Your data is not sold and not used for advertising.',
  },
  {
    title: 'Imports use OpenAI',
    description:
      'When you import a PDF, its text is sent to OpenAI to pick out the transactions. If you would rather not, add them by hand and nothing is sent.',
  },
];

export default function PrivacySection() {
  return (
    <dl className="grid border-b lg:grid-cols-3 lg:gap-x-8">
      {FACTS.map(({ title, description }) => (
        <div key={title} className="border-t py-6">
          <dt className="text-lg font-semibold tracking-tight text-ink">{title}</dt>
          <dd className="mt-2 max-w-md text-pretty leading-relaxed text-muted">{description}</dd>
        </div>
      ))}
    </dl>
  );
}
