'use client';

import { useState, useMemo } from 'react';
import { useBudgets } from '@/lib/hooks/use-budgets';
import { useCategories } from '@/lib/hooks/use-categories';
import { useMonthlyAnalytics } from '@/lib/hooks/use-analytics';
import { mapBudget } from '@/lib/api/mappers';
import { budgetDateForMonth } from '@/lib/dates';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Icon from '@/components/ui/Icon';
import MonthStepper from '@/components/ui/MonthStepper';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import BudgetSummaryCards from '@/components/dashboard/budgets/BudgetSummaryCards';
import SpendingTrendChart from '@/components/dashboard/budgets/SpendingTrendChart';
import CategoryBudgetList from '@/components/dashboard/budgets/CategoryBudgetList';
import BudgetFormDialog from '@/components/dashboard/budgets/BudgetFormDialog';
import type { ApiBudget } from '@/lib/api/types';

const MONTH_NAMES = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

export default function BudgetsPage() {
  const now = new Date();
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  // Form dialog state
  const [formOpen, setFormOpen] = useState(false);
  const [editingBudget, setEditingBudget] = useState<ApiBudget | null>(null);

  const query = useBudgets({
    activeOnly: true,
    date: budgetDateForMonth(year, month),
  });
  const { data: budgetsData, isLoading } = query;
  const categoriesQuery = useCategories();
  const categories = useMemo(() => categoriesQuery.data ?? [], [categoriesQuery.data]);
  const { data: analyticsData } = useMonthlyAnalytics(year, month);

  const mappedBudgets = useMemo(() => {
    return (budgetsData ?? []).map((b) => mapBudget(b, categories));
  }, [budgetsData, categories]);

  const totalBudgeted = mappedBudgets.reduce((sum, b) => sum + b.budgeted, 0);
  const totalSpent = mappedBudgets.reduce((sum, b) => sum + b.spent, 0);
  const leftToSpend = totalBudgeted - totalSpent;

  const isCurrentMonth = year === now.getFullYear() && month === now.getMonth() + 1;
  const daysInMonth = new Date(year, month, 0).getDate();
  const daysRemaining = isCurrentMonth ? daysInMonth - now.getDate() : 0;

  const currentMonthLabel = `${MONTH_NAMES[month - 1]} ${year}`;

  const handlePrevMonth = () => {
    if (month === 1) { setMonth(12); setYear(year - 1); }
    else setMonth(month - 1);
  };

  const handleNextMonth = () => {
    if (month === 12) { setMonth(1); setYear(year + 1); }
    else setMonth(month + 1);
  };

  // Spending trend from analytics (if available), otherwise show empty
  const spendingTrend = analyticsData
    ? [] // No direct spending trend from backend
    : [];

  return (
    <div className="mx-auto max-w-7xl">
      <PageHeader title="Budgets">
        <MonthStepper label={currentMonthLabel} onPrev={handlePrevMonth} onNext={isCurrentMonth ? undefined : handleNextMonth} />
        <Button size="sm" onClick={() => { setEditingBudget(null); setFormOpen(true); }}>
          <Icon name="add" />
          Add budget
        </Button>
      </PageHeader>

      {/* Loading/Error */}
      {isLoading && (
        <Card>
          <SkeletonRows rows={6} label="Loading budgets" />
        </Card>
      )}

      {!isLoading && !budgetsData && (
        <Card>
          <LoadError title="Budgets could not be loaded" query={query} />
        </Card>
      )}

      {categoriesQuery.isError && !categoriesQuery.data && (
        <Card className="mb-4">
          <LoadError title="Categories could not be loaded" query={categoriesQuery} />
        </Card>
      )}

      {budgetsData && (
        <>
          {/* Summary Cards */}
          <BudgetSummaryCards
            leftToSpend={leftToSpend}
            totalBudgeted={totalBudgeted}
            daysRemaining={daysRemaining}
            totalDaysInMonth={daysInMonth}
          />

          {/* Spending Trend Chart - only show if we have data */}
          {spendingTrend.length > 0 && (
            <SpendingTrendChart data={spendingTrend} />
          )}

          {/* Category Budget List */}
          <CategoryBudgetList
            budgets={mappedBudgets}
            onEdit={(budget) => {
              const raw = budgetsData.find((b) => b.id === budget.id);
              if (raw) { setEditingBudget(raw); setFormOpen(true); }
            }}
          />
        </>
      )}

      {/* Budget Form Dialog */}
      <BudgetFormDialog
        open={formOpen}
        onOpenChange={setFormOpen}
        budget={editingBudget}
      />
    </div>
  );
}
