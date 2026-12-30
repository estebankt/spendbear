'use client';

import BudgetLine from '@/components/ledger/BudgetLine';
import IconButton from '@/components/ui/IconButton';
import { CategoryBudget } from '@/lib/types';
import { useDeleteBudget } from '@/lib/hooks/use-budgets';

interface CategoryBudgetItemProps {
  budget: CategoryBudget;
  onEdit?: (budget: CategoryBudget) => void;
}

export default function CategoryBudgetItem({ budget, onEdit }: CategoryBudgetItemProps) {
  const deleteMutation = useDeleteBudget();

  const handleDelete = () => {
    if (confirm('Delete this budget?')) {
      deleteMutation.mutate(budget.id);
    }
  };

  return (
    <BudgetLine
      budget={budget}
      actions={
        <span className="-my-1 -mr-2 flex">
          <IconButton icon="edit" label={`Edit ${budget.category} budget`} onClick={() => onEdit?.(budget)} />
          <IconButton
            icon="delete"
            label={`Delete ${budget.category} budget`}
            onClick={handleDelete}
            disabled={deleteMutation.isPending}
          />
        </span>
      }
    />
  );
}
