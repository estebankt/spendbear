import Link from 'next/link';
import Logo from '@/components/ui/Logo';

export default function Footer() {
  return (
    <footer className="border-t">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-gutter py-8 text-sm text-muted">
        <Logo />
        <nav aria-label="Footer" className="flex gap-6">
          <Link href="/privacy" className="hover:text-ink">Privacy</Link>
          <Link href="/terms" className="hover:text-ink">Terms</Link>
          <a href="/auth/login" className="hover:text-ink">Log in</a>
        </nav>
      </div>
    </footer>
  );
}
