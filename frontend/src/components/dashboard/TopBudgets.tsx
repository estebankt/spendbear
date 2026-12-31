'use client';

import { useMemo } from 'react';
import BudgetLine from '@/components/ledger/BudgetLine';
import Card from '@/components/ui/Card';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import StateMessage from '@/components/ui/StateMessage';
import { useBudgets } from '@/lib/hooks/use-budgets';
import { useCategories } from '@/lib/hooks/use-categories';
import { mapBudget } from '@/lib/api/mappers';
import { budgetDateForMonth } from '@/lib/dates';

export default function TopBudgets() {
  const now = new Date();
  const query = useBudgets({
    activeOnly: true,
    date: budgetDateForMonth(now.getFullYear(), now.getMonth() + 1, now),
  });
  const { data: budgetsData, isLoading } = query;
  const { data: categories = [] } = useCategories();

  const budgets = useMemo(() => {
    return (budgetsData ?? [])
      .filter((b) => !b.isPaused)
      .map((b) => mapBudget(b, categories))
      .sort((a, b) => b.percentageUsed - a.percentageUsed)
      .slice(0, 3);
  }, [budgetsData, categories]);

  return (
    <Card title="Budgets" description="Closest to limit" action={{ href: '/dashboard/budgets', label: 'View all' }}>
      {isLoading ? (
        <SkeletonRows rows={3} label="Loading budgets" />
      ) : !budgetsData ? (
        <LoadError title="Budgets could not be loaded" query={query} />
      ) : budgets.length === 0 ? (
        <StateMessage kind="empty" title="No budgets set" description="Set a limit on the Budgets page." />
      ) : (
        <div className="divide-y">
          {budgets.map((budget) => (
            <BudgetLine key={budget.id} budget={budget} />
          ))}
        </div>
      )}
    </Card>
  );
}
