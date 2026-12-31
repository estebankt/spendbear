import Link from 'next/link';
import Logo from '@/components/ui/Logo';
import Footer from './Footer';

/** Must be a mailbox that somebody reads. */
const CONTACT_EMAIL = 'iamguillen@gmail.com';

/** The last section of both pages */
export const CONTACT = {
  title: 'Contact',
  paragraphs: [
    <>
      SpendBear is run by Mario Guillen. For questions, write to{' '}
      <a href={`mailto:${CONTACT_EMAIL}`} className="font-medium text-accent hover:underline">{CONTACT_EMAIL}</a>.
    </>,
  ],
};

interface LegalPageProps {
  title: string;
  /** The day the text last changed, in words */
  updated: string;
  intro: string;
  sections: { title: string; paragraphs?: React.ReactNode[]; list?: React.ReactNode[] }[];
}

export default function LegalPage({ title, updated, intro, sections }: LegalPageProps) {
  return (
    <>
      <header className="border-b">
        <div className="mx-auto flex h-14 max-w-7xl items-center px-gutter">
          <Link href="/home" aria-label="SpendBear, home"><Logo /></Link>
        </div>
      </header>
      <main className="mx-auto max-w-2xl px-gutter py-section">
        <h1 className="text-[clamp(1.75rem,4vw,2.75rem)] font-semibold leading-[1.1] tracking-[-0.03em] text-ink">{title}</h1>
        <p className="mt-3 text-sm text-muted">Last changed on {updated}</p>
        <p className="mt-8 text-pretty text-[17px] leading-relaxed text-ink">{intro}</p>
        {sections.map((section) => (
          <section key={section.title} className="mt-10">
            <h2 className="text-lg font-semibold tracking-tight text-ink">{section.title}</h2>
            {section.paragraphs?.map((paragraph, index) => (
              <p key={index} className="mt-3 text-pretty leading-relaxed text-muted">{paragraph}</p>
            ))}
            {section.list && (
              <ul className="mt-3 divide-y border-y text-muted">
                {section.list.map((item, index) => (
                  <li key={index} className="py-3 leading-relaxed">{item}</li>
                ))}
              </ul>
            )}
          </section>
        ))}
      </main>
      <Footer />
    </>
  );
}
