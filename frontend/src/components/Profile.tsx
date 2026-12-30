'use client';
import Icon from '@/components/ui/Icon';
import { useUser } from '@auth0/nextjs-auth0/client';

export default function Profile() {
  const { user, isLoading } = useUser();

  if (isLoading) {
    return (
      <div className="flex items-center gap-2 text-muted">
        <Icon name="progress_activity" />
        <p className="text-sm">Loading...</p>
      </div>
    );
  }

  if (!user) {
    return null;
  }

  return (
    <div className="flex items-center gap-3 p-3 rounded-card bg-sunken">
      {user.picture ? (
        <img
          src={user.picture}
          alt={user.name || 'User'}
          className="w-10 h-10 rounded-full"
        />
      ) : (
        <div className="w-10 h-10 rounded-full bg-accent flex items-center justify-center text-on-accent font-semibold">
          {user.name?.charAt(0) || 'U'}
        </div>
      )}
      <div className="flex-1 min-w-0">
        <p className="text-sm font-medium text-ink truncate">
          {user.name || 'User'}
        </p>
        <p className="text-xs text-muted truncate">
          {user.email || 'No email'}
        </p>
      </div>
    </div>
  );
}