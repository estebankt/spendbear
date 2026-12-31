'use client';

import { AnimatePresence } from 'motion/react';
import * as m from 'motion/react-m';
import { useState } from 'react';
import BudgetLine from '@/components/ledger/BudgetLine';
import ConfirmDialog from '@/components/ui/ConfirmDialog';
import IconButton from '@/components/ui/IconButton';
import { CategoryBudget } from '@/lib/types';
import { useDeleteBudget, usePauseBudget } from '@/lib/hooks/use-budgets';

interface CategoryBudgetItemProps {
  budget: CategoryBudget;
  onEdit?: (budget: CategoryBudget) => void;
}

export default function CategoryBudgetItem({ budget, onEdit }: CategoryBudgetItemProps) {
  const deleteMutation = useDeleteBudget();
  const pauseMutation = usePauseBudget();

  const [isDeleting, setIsDeleting] = useState(false);

  return (
    <m.div initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }}>
      <BudgetLine
        budget={budget}
        actions={
          <span className="-my-1 -mr-2 flex">
            <IconButton
              icon={budget.isPaused ? 'play_arrow' : 'pause'}
              label={`${budget.isPaused ? 'Resume' : 'Pause'} ${budget.name} budget`}
              onClick={() => pauseMutation.mutate({ id: budget.id, isPaused: !budget.isPaused })}
              disabled={pauseMutation.isPending}
            />
            <IconButton icon="edit" label={`Edit ${budget.name} budget`} onClick={() => onEdit?.(budget)} />
            <IconButton
              icon="delete"
              label={`Delete ${budget.name} budget`}
              onClick={() => setIsDeleting(true)}
            />
          </span>
        }
      />
      <AnimatePresence>
        {isDeleting && (
          <ConfirmDialog
            title="Delete this budget?"
            description={`"${budget.name}" stops renewing, and you get no more warnings from it. Your transactions stay.`}
            busy={deleteMutation.isPending}
            onConfirm={() => deleteMutation.mutate(budget.id, { onSuccess: () => setIsDeleting(false) })}
            onClose={() => setIsDeleting(false)}
          />
        )}
      </AnimatePresence>
    </m.div>
  );
}
