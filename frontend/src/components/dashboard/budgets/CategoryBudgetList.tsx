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
  // Sort budgets by percentage used (highest first)
  const sortedBudgets = [...budgets].sort((a, b) => b.percentageUsed - a.percentageUsed);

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

  const over = budgets.filter((b) => b.isOverBudget).length;
  const near = budgets.filter((b) => b.isNearLimit && !b.isOverBudget).length;

  return (
    <Card title="All budgets" description={`${over} over, ${near} near limit`}>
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
