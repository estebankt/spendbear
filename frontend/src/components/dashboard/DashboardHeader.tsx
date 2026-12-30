'use client';

import { getFirstName } from '@/lib/utils';
import Button from '@/components/ui/Button';
import Icon from '@/components/ui/Icon';
import PageHeader from '@/components/ui/PageHeader';
import NotificationDropdown from './NotificationDropdown';

interface DashboardHeaderProps {
  user: {
    name?: string;
  };
}

export default function DashboardHeader({ user }: DashboardHeaderProps) {
  const greeting = user.name ? `Hi, ${getFirstName(user.name)}.` : 'Hi.';

  return (
    <PageHeader title="Dashboard" description={`${greeting} Totals are for this month.`}>
      <Button href="/dashboard/transactions?new=1" size="sm">
        <Icon name="add" />
        Add transaction
      </Button>
      <NotificationDropdown />
    </PageHeader>
  );
}
