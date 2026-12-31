import StatStrip from '@/components/ui/StatStrip';
import { totalsByPeriod } from '@/lib/budget-totals';
import type { CategoryBudget } from '@/lib/types';
import { formatCurrency } from '@/lib/utils';

interface BudgetSummaryCardsProps {
  budgets: CategoryBudget[];
  daysRemaining: number;
  totalDaysInMonth: number;
}

export default function BudgetSummaryCards({ budgets, daysRemaining, totalDaysInMonth }: BudgetSummaryCardsProps) {
  return (
    <StatStrip
      className="mb-4"
      stats={[
        ...totalsByPeriod(budgets).map(({ period, budgeted, spent }) => ({
          label: `${period} budget left`,
          value: formatCurrency(budgeted - spent),
          tone: spent > budgeted ? ('negative' as const) : ('neutral' as const),
          note: `of ${formatCurrency(budgeted)}`,
        })),
        {
          label: 'Days left in the month',
          value: String(daysRemaining),
          note: `${totalDaysInMonth - daysRemaining} of ${totalDaysInMonth} elapsed`,
        },
      ]}
    />
  );
}
