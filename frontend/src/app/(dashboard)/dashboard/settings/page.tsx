'use client';

import YourData from '@/components/dashboard/settings/YourData';
import Card from '@/components/ui/Card';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';
import { useCurrentUser } from '@/lib/hooks/use-identity';
import { cn } from '@/lib/utils';

export default function SettingsPage() {
  const { data: user, isLoading, isError } = useCurrentUser();

  const details = [
    { label: 'First name', value: user?.firstName || 'Not set' },
    { label: 'Last name', value: user?.lastName || 'Not set' },
    { label: 'Email', value: user?.email },
    { label: 'User ID', value: user?.id, mono: true },
  ];

  return (
    <div className="mx-auto max-w-3xl">
      <PageHeader title="Settings" />

      <div className="grid gap-4">
        <Card title="Profile">
          {isLoading ? (
            <SkeletonRows rows={4} label="Loading profile" />
          ) : isError ? (
            <StateMessage kind="error" title="Your profile could not be loaded" description="Reload the page to try again." />
          ) : (
            <dl className="divide-y">
              {details.map(({ label, value, mono }) => (
                <div key={label} className="grid gap-x-4 px-card py-2.5 text-sm sm:grid-cols-[10rem_1fr]">
                  <dt className="text-muted">{label}</dt>
                  <dd className={cn('break-words text-ink', mono && 'font-mono text-[13px]')}>{value}</dd>
                </div>
              ))}
            </dl>
          )}
        </Card>

        <YourData />

        <Card title="Not available yet">
          <ul className="divide-y text-sm">
            <li className="px-card py-2.5">
              <span className="font-medium text-ink">Security.</span>{' '}
              <span className="text-muted">Password and authentication settings.</span>
            </li>
            <li className="px-card py-2.5">
              <span className="font-medium text-ink">Notifications.</span>{' '}
              <span className="text-muted">How you want to be alerted.</span>
            </li>
          </ul>
        </Card>
      </div>
    </div>
  );
}
