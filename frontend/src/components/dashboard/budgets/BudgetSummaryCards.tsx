import StatStrip from '@/components/ui/StatStrip';
import { formatCurrency } from '@/lib/utils';

interface BudgetSummaryCardsProps {
  leftToSpend: number;
  totalBudgeted: number;
  daysRemaining: number;
  totalDaysInMonth: number;
}

export default function BudgetSummaryCards({
  leftToSpend,
  totalBudgeted,
  daysRemaining,
  totalDaysInMonth,
}: BudgetSummaryCardsProps) {
  const daysElapsed = totalDaysInMonth - daysRemaining;

  return (
    <StatStrip
      className="mb-4"
      stats={[
        {
          label: 'Left to spend',
          value: formatCurrency(leftToSpend),
          tone: leftToSpend < 0 ? 'negative' : 'neutral',
          note: totalBudgeted > 0 ? `${Math.round((leftToSpend / totalBudgeted) * 100)}% of total` : undefined,
        },
        { label: 'Total budgeted', value: formatCurrency(totalBudgeted) },
        {
          label: 'Days remaining',
          value: String(daysRemaining),
          note: `${daysElapsed} of ${totalDaysInMonth} elapsed`,
        },
      ]}
    />
  );
}
