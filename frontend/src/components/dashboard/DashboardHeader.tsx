'use client';

import { useCurrentUser } from '@/lib/hooks/use-identity';
import { getFirstName } from '@/lib/utils';
import Button from '@/components/ui/Button';
import Icon from '@/components/ui/Icon';
import PageHeader from '@/components/ui/PageHeader';

interface DashboardHeaderProps {
  user: {
    name?: string;
  };
}

export default function DashboardHeader({ user }: DashboardHeaderProps) {
  const { data: account } = useCurrentUser();
  const name = account?.firstName || (user.name && getFirstName(user.name));
  const greeting = name ? `Hi, ${name}.` : 'Hi.';

  return (
    <PageHeader title="Dashboard" description={`${greeting} Totals are for this month.`}>
      <Button href="/dashboard/transactions?new=1" size="sm">
        <Icon name="add" />
        Add transaction
      </Button>
    </PageHeader>
  );
}
