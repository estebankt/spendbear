import Logo from '@/components/ui/Logo';

export default function Footer() {
  return (
    <footer className="border-t">
      <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-4 px-gutter py-8 text-sm text-muted">
        <Logo />
        <a href="/auth/login" className="hover:text-ink">Log in</a>
      </div>
    </footer>
  );
}
