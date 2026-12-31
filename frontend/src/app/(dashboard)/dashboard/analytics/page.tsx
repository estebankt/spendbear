'use client';

import { useRouter } from 'next/navigation';
import { useRangeAnalytics } from '@/lib/hooks/use-analytics';
import { useCategories } from '@/lib/hooks/use-categories';
import { useUrlParams } from '@/lib/hooks/use-url-params';
import { mapCategoryAmounts } from '@/lib/api/mappers';
import { formatRange, isCalendarDate, rangePresets } from '@/lib/dates';
import BiggestChanges from '@/components/dashboard/analytics/BiggestChanges';
import SpendingChart from '@/components/dashboard/analytics/SpendingChart';
import CategoryBars from '@/components/ledger/CategoryBars';
import Card from '@/components/ui/Card';
import DateRangePicker from '@/components/ui/DateRangePicker';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import StateMessage from '@/components/ui/StateMessage';
import StatStrip from '@/components/ui/StatStrip';
import { cn, formatCurrency } from '@/lib/utils';

/** "12% more than before", or nothing when there is nothing to compare with. */
function comparison(now: number, before: number): string | undefined {
  if (before <= 0) return undefined;
  const percent = Math.round((now / before - 1) * 100);
  if (percent === 0) return 'Same as before';
  return `${Math.abs(percent)}% ${percent > 0 ? 'more' : 'less'} than before`;
}

export default function AnalyticsPage() {
  const router = useRouter();
  const [params, setParams] = useUrlParams();
  const from = params.get('from');
  const to = params.get('to');
  const range = isCalendarDate(from) && isCalendarDate(to) && from <= to ? { from, to } : rangePresets()[0];

  const query = useRangeAnalytics(range);
  const { data: summary, isLoading, isPlaceholderData } = query;
  const { data: categories = [] } = useCategories();

  const openCategory = (categoryId: string) => {
    if (!summary) return;
    const filters = { category: categoryId, type: 'Expense', from: summary.current.from, to: summary.current.to };
    router.push(`/dashboard/transactions?${new URLSearchParams(filters)}`);
  };

  return (
    <div className="mx-auto max-w-7xl">
      <PageHeader title="Analytics" description={formatRange(range)}>
        <DateRangePicker value={range} onChange={(next) => next && setParams({ from: next.from, to: next.to })} />
      </PageHeader>

      {isLoading && (
        <Card>
          <SkeletonRows rows={8} label="Loading analytics" />
        </Card>
      )}

      {!isLoading && !summary && (
        <Card>
          <LoadError title="Analytics could not be loaded" query={query} />
        </Card>
      )}

      {summary && (
        <div aria-busy={isPlaceholderData} className={cn('transition-opacity', isPlaceholderData && 'opacity-60')}>
          <StatStrip
            className="mb-4"
            stats={[
              {
                label: 'Income',
                value: formatCurrency(summary.current.totalIncome),
                tone: summary.current.totalIncome > 0 ? 'positive' : 'neutral',
                note: comparison(summary.current.totalIncome, summary.previous.totalIncome),
              },
              {
                label: 'Spent',
                value: formatCurrency(summary.current.totalExpense),
                note: comparison(summary.current.totalExpense, summary.previous.totalExpense),
              },
              {
                label: 'Net',
                value: formatCurrency(summary.current.totalIncome - summary.current.totalExpense),
                tone: summary.current.totalIncome < summary.current.totalExpense ? 'negative' : 'neutral',
              },
            ]}
          />

          {summary.dailySpending.length > 0 && <SpendingChart range={summary.current} daily={summary.dailySpending} />}

          <div className="grid items-start gap-4 lg:grid-cols-[3fr_2fr] lg:has-[>:only-child]:grid-cols-1">
            <Card title="Spending by category" description="Choose one to see its transactions">
              {summary.dailySpending.length === 0 ? (
                <StateMessage kind="empty" title="No spending in this period" />
              ) : (
                <CategoryBars
                  categories={mapCategoryAmounts(summary.current.spendingByCategory, categories)}
                  onSelect={openCategory}
                />
              )}
            </Card>
            <BiggestChanges summary={summary} categories={categories} />
          </div>
        </div>
      )}
    </div>
  );
}
