'use client';

import { useState, useMemo } from 'react';
import { useMonthlyAnalytics } from '@/lib/hooks/use-analytics';
import { useCategories } from '@/lib/hooks/use-categories';
import { mapMonthlySummary } from '@/lib/api/mappers';
import CategoryBars from '@/components/ledger/CategoryBars';
import Card from '@/components/ui/Card';
import MonthStepper from '@/components/ui/MonthStepper';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import StateMessage from '@/components/ui/StateMessage';
import StatStrip from '@/components/ui/StatStrip';
import { formatCurrency } from '@/lib/utils';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

export default function AnalyticsPage() {
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  const query = useMonthlyAnalytics(year, month);
  const { data: analyticsData, isLoading } = query;
  const { data: categories = [] } = useCategories();

  const analytics = useMemo(() => {
    if (!analyticsData) return null;
    return mapMonthlySummary(analyticsData, categories);
  }, [analyticsData, categories]);

  const currentPeriodLabel = `${MONTH_NAMES[month - 1]} ${year}`;

  const handlePrevPeriod = () => {
    if (month === 1) { setMonth(12); setYear(year - 1); }
    else setMonth(month - 1);
  };

  const handleNextPeriod = () => {
    if (month === 12) { setMonth(1); setYear(year + 1); }
    else setMonth(month + 1);
  };

  return (
    <div className="mx-auto max-w-7xl">
      <PageHeader title="Analytics">
        <MonthStepper label={currentPeriodLabel} onPrev={handlePrevPeriod} onNext={handleNextPeriod} />
      </PageHeader>

      {isLoading && (
        <Card>
          <SkeletonRows rows={8} label="Loading analytics" />
        </Card>
      )}

      {!isLoading && !analytics && (
        <Card>
          <LoadError title="Analytics could not be loaded" query={query} />
        </Card>
      )}

      {analytics && (
        <>
          <StatStrip
            className="mb-4"
            stats={[
              {
                label: 'Income',
                value: formatCurrency(analytics.totalIncome),
                tone: analytics.totalIncome > 0 ? 'positive' : 'neutral',
              },
              { label: 'Spent', value: formatCurrency(analytics.totalSpending) },
              {
                label: 'Net',
                value: formatCurrency(analytics.netSavings),
                tone: analytics.netSavings < 0 ? 'negative' : 'neutral',
              },
            ]}
          />

          <Card title="Spending by category" description="Share of everything spent this period">
            {analytics.categoryBreakdown.length === 0 ? (
              <StateMessage kind="empty" title="No spending in this period" />
            ) : (
              <CategoryBars categories={analytics.categoryBreakdown} />
            )}
          </Card>
        </>
      )}
    </div>
  );
}
