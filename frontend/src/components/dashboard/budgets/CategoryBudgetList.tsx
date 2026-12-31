import { AnimatePresence } from 'motion/react';
import Card from '@/components/ui/Card';
import StateMessage from '@/components/ui/StateMessage';
import type { BudgetInMonth } from '@/lib/budget-periods';
import type { CategoryBudget } from '@/lib/types';
import CategoryBudgetItem from './CategoryBudgetItem';

interface CategoryBudgetListProps {
  budgets: BudgetInMonth[];
  onEdit?: (budget: CategoryBudget) => void;
}

export default function CategoryBudgetList({ budgets, onEdit }: CategoryBudgetListProps) {
  // Closest to the limit first, paused ones last
  const sortedBudgets = [...budgets].sort(
    ({ main: a }, { main: b }) => Number(a.isPaused) - Number(b.isPaused) || b.percentageUsed - a.percentageUsed
  );

  if (budgets.length === 0) {
    return (
      <Card>
        <StateMessage
          kind="empty"
          title="No budgets set"
          description="Add one to set a limit and get a warning before you reach it."
        />
      </Card>
    );
  }

  const paused = budgets.filter(({ main }) => main.isPaused).length;
  const active = budgets.filter(({ main }) => !main.isPaused);
  const over = active.filter(({ main }) => main.isOverBudget).length;
  const near = active.filter(({ main }) => main.isNearLimit && !main.isOverBudget).length;

  return (
    <Card title="All budgets" description={`${over} over, ${near} near limit${paused > 0 ? `, ${paused} paused` : ''}`}>
      <div className="divide-y">
        <AnimatePresence initial={false}>
          {sortedBudgets.map(({ main, others }) => (
            <CategoryBudgetItem key={main.seriesId} budget={main} others={others} onEdit={onEdit} />
          ))}
        </AnimatePresence>
      </div>
    </Card>
  );
}
