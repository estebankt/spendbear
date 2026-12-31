'use client';

import { AnimatePresence } from 'motion/react';
import * as m from 'motion/react-m';
import { useState } from 'react';
import BudgetLine from '@/components/ledger/BudgetLine';
import ConfirmDialog from '@/components/ui/ConfirmDialog';
import Icon from '@/components/ui/Icon';
import IconButton from '@/components/ui/IconButton';
import type { CategoryBudget } from '@/lib/types';
import { formatRange } from '@/lib/dates';
import { useDeleteBudget, usePauseBudget } from '@/lib/hooks/use-budgets';

interface CategoryBudgetItemProps {
  budget: CategoryBudget;
  /** Other periods of the same budget in this month */
  others: CategoryBudget[];
  onEdit?: (budget: CategoryBudget) => void;
}

export default function CategoryBudgetItem({ budget, others, onEdit }: CategoryBudgetItemProps) {
  const over = others.filter((period) => period.isOverBudget).length;

  return (
    <m.div initial={{ opacity: 0 }} animate={{ opacity: 1 }} exit={{ opacity: 0 }}>
      <Period budget={budget} label={`${budget.name} budget`} canPause onEdit={onEdit} />
      {others.length > 0 && (
        <details className="group pb-1.5">
          <summary className="mx-card flex w-fit cursor-pointer list-none items-center gap-1 rounded-control py-1 text-xs text-muted hover:text-ink [&::-webkit-details-marker]:hidden">
            <Icon name="chevron_right" size={16} className="transition-transform group-open:rotate-90" />
            {others.length} other {others.length === 1 ? 'period' : 'periods'} this month
            {over > 0 && <span className="font-medium text-negative">({over} over)</span>}
          </summary>
          {others.map((period) => (
            <Period
              key={period.id}
              budget={period}
              label={`${period.name} budget, ${formatRange(period.range)}`}
              onEdit={onEdit}
            />
          ))}
        </details>
      )}
    </m.div>
  );
}

interface PeriodProps {
  budget: CategoryBudget;
  /** Names the budget in the buttons, for screen readers */
  label: string;
  canPause?: boolean;
  onEdit?: (budget: CategoryBudget) => void;
}

function Period({ budget, label, canPause = false, onEdit }: PeriodProps) {
  const deleteMutation = useDeleteBudget();
  const pauseMutation = usePauseBudget();

  const [isDeleting, setIsDeleting] = useState(false);

  return (
    <>
      <BudgetLine
        budget={budget}
        dates={formatRange(budget.range)}
        actions={
          <span className="-my-1 -mr-2 flex">
            {canPause && (
              <IconButton
                icon={budget.isPaused ? 'play_arrow' : 'pause'}
                label={`${budget.isPaused ? 'Resume' : 'Pause'} ${label}`}
                onClick={() => pauseMutation.mutate({ id: budget.id, isPaused: !budget.isPaused })}
                disabled={pauseMutation.isPending}
              />
            )}
            <IconButton icon="edit" label={`Edit ${label}`} onClick={() => onEdit?.(budget)} />
            <IconButton icon="delete" label={`Delete ${label}`} onClick={() => setIsDeleting(true)} />
          </span>
        }
      />
      <AnimatePresence>
        {isDeleting && (
          <ConfirmDialog
            title="Delete this budget?"
            description={
              `"${budget.name}" stops renewing, and you get no more warnings from it. ` +
              (budget.hasEnded
                ? `This period (${formatRange(budget.range)}) is removed. Others that are over stay, and so do your transactions.`
                : 'Periods that are over stay in past months, and so do your transactions.')
            }
            busy={deleteMutation.isPending}
            onConfirm={() => deleteMutation.mutate(budget.id, { onSuccess: () => setIsDeleting(false) })}
            onClose={() => setIsDeleting(false)}
          />
        )}
      </AnimatePresence>
    </>
  );
}
