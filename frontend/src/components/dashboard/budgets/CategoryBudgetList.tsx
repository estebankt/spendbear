import { AnimatePresence } from 'motion/react';
import Card from '@/components/ui/Card';
import StateMessage from '@/components/ui/StateMessage';
import { CategoryBudget } from '@/lib/types';
import CategoryBudgetItem from './CategoryBudgetItem';

interface CategoryBudgetListProps {
  budgets: CategoryBudget[];
  onEdit?: (budget: CategoryBudget) => void;
}

export default function CategoryBudgetList({ budgets, onEdit }: CategoryBudgetListProps) {
  // Closest to the limit first, paused ones last
  const sortedBudgets = [...budgets].sort(
    (a, b) => Number(a.isPaused) - Number(b.isPaused) || b.percentageUsed - a.percentageUsed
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

  const paused = budgets.filter((b) => b.isPaused).length;
  const active = budgets.filter((b) => !b.isPaused);
  const over = active.filter((b) => b.isOverBudget).length;
  const near = active.filter((b) => b.isNearLimit && !b.isOverBudget).length;

  return (
    <Card title="All budgets" description={`${over} over, ${near} near limit${paused > 0 ? `, ${paused} paused` : ''}`}>
      <div className="divide-y">
        <AnimatePresence initial={false}>
          {sortedBudgets.map((budget) => (
            <CategoryBudgetItem key={budget.id} budget={budget} onEdit={onEdit} />
          ))}
        </AnimatePresence>
      </div>
    </Card>
  );
}
