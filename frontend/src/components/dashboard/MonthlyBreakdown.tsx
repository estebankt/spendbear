'use client';

import { useMemo } from 'react';
import CategoryBars from '@/components/ledger/CategoryBars';
import Card from '@/components/ui/Card';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import StateMessage from '@/components/ui/StateMessage';
import { mapMonthlySummary } from '@/lib/api/mappers';
import { useMonthlyAnalytics } from '@/lib/hooks/use-analytics';
import { useCategories } from '@/lib/hooks/use-categories';

export default function MonthlyBreakdown() {
  const now = new Date();
  const query = useMonthlyAnalytics(now.getFullYear(), now.getMonth() + 1);
  const { data, isLoading } = query;
  const { data: categories = [] } = useCategories();

  const topCategories = useMemo(
    () => (data ? mapMonthlySummary(data, categories).topCategories : []),
    [data, categories]
  );

  return (
    <Card
      title="Spending by category"
      description="This month"
      action={{ href: '/dashboard/analytics', label: 'View all' }}
    >
      {isLoading ? (
        <SkeletonRows label="Loading spending by category" />
      ) : !data ? (
        <LoadError title="Spending could not be loaded" query={query} />
      ) : topCategories.length === 0 ? (
        <StateMessage kind="empty" title="No spending this month" />
      ) : (
        <CategoryBars categories={topCategories} />
      )}
    </Card>
  );
}
