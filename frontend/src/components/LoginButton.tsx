'use client';

export default function LoginButton() {
  return (
    <a
      href="/auth/login"
      className="inline-flex h-11 items-center justify-center rounded-control bg-accent px-5 text-sm font-medium text-on-accent transition-colors hover:bg-accent/90"
    >
      Log in
    </a>
  );
}