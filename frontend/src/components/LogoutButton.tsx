'use client';
import Icon from '@/components/ui/Icon';

export default function LogoutButton() {
  return (
    <a
      href="/auth/logout"
      className="inline-flex items-center gap-2 px-4 py-2 rounded-control text-sm font-medium text-muted hover:text-ink transition-colors"
    >
      <Icon name="logout" />
      Log out
    </a>
  );
}