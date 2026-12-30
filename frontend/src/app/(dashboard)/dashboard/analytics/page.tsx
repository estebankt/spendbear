'use client';

import { useState, useMemo } from 'react';
import { useMonthlyAnalytics } from '@/lib/hooks/use-analytics';
import { useCategories } from '@/lib/hooks/use-categories';
import { mapMonthlySummary } from '@/lib/api/mappers';
import CategoryBars from '@/components/ledger/CategoryBars';
import Card from '@/components/ui/Card';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';
import StatStrip from '@/components/ui/StatStrip';
import { formatCurrency } from '@/lib/utils';
import PeriodSelector from '@/components/dashboard/analytics/PeriodSelector';

type Period = 'month' | 'quarter' | 'year';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

export default function AnalyticsPage() {
  const [selectedPeriod, setSelectedPeriod] = useState<Period>('month');
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  const { data: analyticsData, isLoading, isError } = useMonthlyAnalytics(year, month);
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
        <PeriodSelector
          selectedPeriod={selectedPeriod}
          onPeriodChange={setSelectedPeriod}
          currentPeriodLabel={currentPeriodLabel}
          onPrev={handlePrevPeriod}
          onNext={handleNextPeriod}
        />
      </PageHeader>

      {isLoading && (
        <Card>
          <SkeletonRows rows={8} label="Loading analytics" />
        </Card>
      )}

      {isError && (
        <Card>
          <StateMessage kind="error" title="Analytics could not be loaded" description="Reload the page to try again." />
        </Card>
      )}

      {!isLoading && !isError && analytics && (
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

      {!isLoading && !isError && !analytics && (
        <Card>
          <StateMessage
            kind="empty"
            title="Nothing to show for this period"
            description="Add transactions dated in this month to see a breakdown."
          />
        </Card>
      )}
    </div>
  );
}
