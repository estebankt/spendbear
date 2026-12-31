'use client';

import { usePathname } from 'next/navigation';
import Link from 'next/link';
import Icon from '@/components/ui/Icon';
import Logo from '@/components/ui/Logo';
import NotificationDropdown from './NotificationDropdown';
import { useCurrentUser } from '@/lib/hooks/use-identity';
import { NAV_ITEMS } from '@/lib/constants';
import { cn } from '@/lib/utils';

interface SidebarProps {
  user: {
    name?: string;
    email?: string;
    picture?: string;
  };
}

const LOGOUT = 'flex h-8 w-8 shrink-0 items-center justify-center rounded-control text-muted transition-colors hover:bg-sunken hover:text-ink';

/** Without a picture, Auth0 gives one with the initials of the email address. Ours follow the name. */
function ownPicture(picture?: string): string | undefined {
  return picture && !/^https:\/\/([a-z]+\.)?(gravatar|auth0)\.com\//.test(picture) ? picture : undefined;
}

function initials(name?: string): string {
  const words = name?.split(/\s+/).filter(Boolean) ?? [];
  const letters = [words[0], words.length > 1 ? words.at(-1) : undefined].map((word) => (word ? [...word][0] : ''));
  return letters.join('').toUpperCase() || 'U';
}

/** Full sidebar from 768px. Below that, a slim top bar; navigation moves to MobileNav. */
export default function Sidebar({ user }: SidebarProps) {
  const pathname = usePathname();
  const { data: account } = useCurrentUser();
  const name = account ? `${account.firstName} ${account.lastName}`.trim() : user.name;
  const picture = ownPicture(user.picture);

  return (
    <aside className="relative flex shrink-0 items-center justify-between border-b bg-surface px-gutter py-2 md:w-52 md:flex-col md:items-stretch md:justify-start md:border-b-0 md:border-r md:p-0">
      <div className="flex flex-1 items-center justify-between gap-2 pr-2 md:flex-none md:py-3 md:pl-4 md:pr-3">
        <Logo />
        <NotificationDropdown />
      </div>

      <nav aria-label="Main" className="hidden flex-1 space-y-0.5 px-2 md:block">
        {NAV_ITEMS.map((item) => {
          const isActive = pathname === item.href;
          return (
            <Link
              key={item.href}
              href={item.href}
              aria-current={isActive ? 'page' : undefined}
              className={cn(
                'flex h-9 items-center gap-2.5 rounded-control px-2 text-sm transition-colors',
                isActive
                  ? 'bg-sunken font-medium text-ink'
                  : 'text-muted hover:bg-sunken hover:text-ink'
              )}
            >
              <Icon name={item.icon} className={isActive ? 'text-accent' : undefined} />
              {item.label}
            </Link>
          );
        })}
      </nav>

      <div className="flex items-center gap-2.5 md:border-t md:p-3">
        {picture ? (
          <img src={picture} alt="" className="h-7 w-7 rounded-full" />
        ) : (
          <span aria-hidden="true" className="flex h-7 w-7 items-center justify-center rounded-full bg-sunken text-xs font-semibold text-ink">
            {initials(name)}
          </span>
        )}
        <div className="hidden min-w-0 flex-1 md:block">
          <p className="truncate text-xs font-medium text-ink">{name || 'User'}</p>
          {user.email && user.email !== name && (
            <p className="truncate text-xs text-muted">{user.email}</p>
          )}
        </div>
        <a href="/auth/logout" aria-label="Log out" title="Log out" className={LOGOUT}>
          <Icon name="logout" />
        </a>
      </div>
    </aside>
  );
}
