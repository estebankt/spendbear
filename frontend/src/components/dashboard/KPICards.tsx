'use client';

import Card from '@/components/ui/Card';
import StateMessage from '@/components/ui/StateMessage';
import StatStrip from '@/components/ui/StatStrip';
import { formatCurrency } from '@/lib/utils';
import { useMonthlyAnalytics } from '@/lib/hooks/use-analytics';

export default function KPICards() {
  const now = new Date();
  const { data, isLoading, error } = useMonthlyAnalytics(now.getFullYear(), now.getMonth() + 1);

  if (error) {
    return (
      <Card className="mb-4">
        <StateMessage kind="error" title="This month's totals could not be loaded" description="Reload the page to try again." />
      </Card>
    );
  }

  const totalIncome = data?.totalIncome ?? 0;
  const totalExpense = data?.totalExpense ?? 0;
  const netBalance = data?.netBalance ?? 0;
  const hasIncome = totalIncome > 0;

  return (
    <StatStrip
      className="mb-4"
      loading={isLoading}
      stats={[
        { label: 'Income', value: formatCurrency(totalIncome), tone: hasIncome ? 'positive' : 'neutral' },
        {
          label: 'Spent',
          value: formatCurrency(totalExpense),
          note: hasIncome ? `${Math.round((totalExpense / totalIncome) * 100)}% of income` : undefined,
        },
        { label: 'Net', value: formatCurrency(netBalance), tone: netBalance < 0 ? 'negative' : 'neutral' },
        {
          label: 'Savings rate',
          value: hasIncome ? `${Math.round((netBalance / totalIncome) * 100)}%` : 'No income yet',
          tone: hasIncome && netBalance < 0 ? 'negative' : 'neutral',
        },
      ]}
    />
  );
}
