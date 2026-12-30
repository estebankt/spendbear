import Logo from '@/components/ui/Logo';
import Button from '@/components/ui/Button';

const SECTIONS = [
  { index: '01', id: 'ledger', label: 'Ledger' },
  { index: '02', id: 'features', label: 'Features' },
  { index: '03', id: 'privacy', label: 'Privacy' },
  { index: '04', id: 'pricing', label: 'Pricing' },
  { index: '05', id: 'about', label: 'About' },
];

export default function Header() {
  return (
    <header className="sticky top-0 z-40 border-b bg-canvas">
      <div className="mx-auto flex h-14 max-w-7xl items-center justify-between px-gutter">
        <Logo />

        <nav aria-label="Sections" className="hidden gap-7 lg:flex">
          {SECTIONS.map(({ index, id, label }) => (
            <a key={id} href={`#${id}`} className="flex items-baseline gap-1.5 text-sm text-ink hover:text-accent">
              <span className="font-mono text-[11px] text-muted">{index}</span>
              {label}
            </a>
          ))}
        </nav>

        <div className="flex items-center gap-1">
          <Button href="/auth/login" variant="ghost" size="sm" className="hidden sm:inline-flex">
            Log in
          </Button>
          <Button href="/auth/login" size="sm">
            Get started
          </Button>
        </div>
      </div>
    </header>
  );
}
