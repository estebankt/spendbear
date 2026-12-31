'use client';

import { AnimatePresence } from 'motion/react';
import { useController, useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { createBudgetSchema, type CreateBudgetInput } from '@/lib/api/schemas';
import { useCreateBudget, useUpdateBudget } from '@/lib/hooks/use-budgets';
import { useCategories } from '@/lib/hooks/use-categories';
import { useAlertPreferences } from '@/lib/hooks/use-notifications';
import { formatRange, todayForInput } from '@/lib/dates';
import Button from '@/components/ui/Button';
import Dialog from '@/components/ui/Dialog';
import Field from '@/components/ui/Field';
import type { ApiBudget } from '@/lib/api/types';

interface BudgetFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  budget: ApiBudget | null; // null = create, non-null = edit
}

export default function BudgetFormDialog({ open, onOpenChange, budget }: BudgetFormDialogProps) {
  // Mounted only while open, so each time starts with the right values. Don't use react-hook-form's
  // `reset` for that: with React's compiler on, the form then ignores what the customer types.
  const { data: preferences } = useAlertPreferences();
  return (
    <AnimatePresence>
      {open && (
        <BudgetForm
          key={budget?.id ?? 'new'}
          budget={budget}
          defaultWarning={preferences?.defaultWarningPercent ?? 80}
          onClose={() => onOpenChange(false)}
        />
      )}
    </AnimatePresence>
  );
}

type Period = CreateBudgetInput['period'];
const PERIODS: Period[] = ['Daily', 'Weekly', 'Monthly', 'Yearly'];

/** Months and years start on their first day, so the budget covers what was spent before today too. */
function suggestedStart(period: Period): string {
  const today = todayForInput();
  if (period === 'Monthly') return `${today.slice(0, 8)}01`;
  if (period === 'Yearly') return `${today.slice(0, 5)}01-01`;
  return today;
}

const ALERT_LEVELS = [50, 75, 90, 100];

interface BudgetFormProps {
  budget: ApiBudget | null;
  /** Percentage suggested for a new budget */
  defaultWarning: number;
  onClose: () => void;
}

function BudgetForm({ budget, defaultWarning, onClose }: BudgetFormProps) {
  const { data: categories = [] } = useCategories();
  const createMutation = useCreateBudget();
  const updateMutation = useUpdateBudget();

  const isEditing = !!budget;

  const {
    control,
    getValues,
    setValue,
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<CreateBudgetInput>({
    resolver: zodResolver(createBudgetSchema),
    defaultValues: budget
      ? {
          name: budget.name,
          amount: budget.amount,
          currency: 'USD',
          period: budget.period as CreateBudgetInput['period'],
          startDate: budget.startDate.slice(0, 10),
          categoryId: budget.categoryId || null,
          alertLevels: budget.alertLevels,
        }
      : {
          name: '',
          amount: 0,
          currency: 'USD',
          period: 'Monthly',
          startDate: suggestedStart('Monthly'),
          categoryId: null,
          alertLevels: [defaultWarning],
        },
  });

  const levels = useController({ control, name: 'alertLevels' }).field;
  const choices = [...new Set([...ALERT_LEVELS, defaultWarning, ...(budget?.alertLevels ?? [])])].sort((a, b) => a - b);

  const handlePeriodChange = (period: Period) => {
    // Leave a date alone that the customer chose
    if (!isEditing && PERIODS.map(suggestedStart).includes(getValues('startDate')))
      setValue('startDate', suggestedStart(period));
  };

  const onSubmit = (data: CreateBudgetInput) => {
    const payload = {
      ...data,
      startDate: new Date(data.startDate).toISOString(),
      categoryId: data.categoryId || null,
    };

    if (isEditing) {
      updateMutation.mutate(
        {
          id: budget.id,
          input: {
            name: payload.name,
            amount: payload.amount,
            period: payload.period,
            startDate: payload.startDate,
            categoryId: payload.categoryId,
            alertLevels: payload.alertLevels,
          },
        },
        { onSuccess: onClose }
      );
    } else {
      createMutation.mutate(payload, {
        onSuccess: onClose,
      });
    }
  };

  const isPending = createMutation.isPending || updateMutation.isPending;

  return (
    <Dialog title={isEditing ? 'Edit budget' : 'New budget'} onClose={onClose}>
      <form onSubmit={handleSubmit(onSubmit)} className="flex min-h-0 flex-col">
        <div className="space-y-3 overflow-y-auto p-card">
          {budget?.hasEnded && (
            <p className="text-xs text-muted">
              This period is over (
              {formatRange({ from: budget.startDate.slice(0, 10), to: budget.endDate.slice(0, 10) })}). Changes
              apply only to it, not to the periods after it.
            </p>
          )}

          <Field label="Name" error={errors.name?.message}>
            <input type="text" {...register('name')} className="field" placeholder="Budget name" />
          </Field>

          <Field label="Amount" error={errors.amount?.message}>
            <input
              type="number"
              step="0.01"
              inputMode="decimal"
              {...register('amount', { valueAsNumber: true })}
              className="field"
              placeholder="0.00"
            />
          </Field>

          <Field label="Category" hint="(optional)" error={errors.categoryId?.message}>
            <select {...register('categoryId', { setValueAs: (value) => value || null })} className="field">
              <option value="">All categories</option>
              {categories.map((cat) => (
                <option key={cat.id} value={cat.id}>
                  {cat.name}
                </option>
              ))}
            </select>
          </Field>

          <Field label="Period" hint="(renews automatically)">
            <select
              {...register('period', { onChange: (event) => handlePeriodChange(event.target.value) })}
              className="field"
            >
              {PERIODS.map((period) => (
                <option key={period}>{period}</option>
              ))}
            </select>
          </Field>

          <Field label="Start date" error={errors.startDate?.message}>
            <input type="date" {...register('startDate')} className="field" />
          </Field>

          <fieldset>
            <legend className="mb-1 text-xs font-medium text-ink">
              Alert me at <span className="font-normal text-muted">(% of the amount, one or more)</span>
            </legend>
            <div className="flex flex-wrap gap-1.5">
              {choices.map((level) => (
                <label
                  key={level}
                  className="flex h-9 cursor-pointer items-center rounded-control border border-control px-3 text-sm text-muted transition-colors has-checked:border-accent has-checked:bg-accent has-checked:font-medium has-checked:text-on-accent has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent"
                >
                  <input
                    type="checkbox"
                    className="sr-only"
                    checked={levels.value.includes(level)}
                    onChange={(event) =>
                      levels.onChange(
                        event.target.checked ? [...levels.value, level] : levels.value.filter((other) => other !== level)
                      )
                    }
                  />
                  {level}%
                </label>
              ))}
            </div>
            {errors.alertLevels?.message && (
              <p role="alert" className="mt-1 text-xs text-danger">{errors.alertLevels.message}</p>
            )}
          </fieldset>
        </div>

        <div className="flex justify-end gap-2 border-t px-card py-3">
          <Button variant="secondary" size="sm" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" size="sm" disabled={isPending}>
            {isPending ? 'Saving...' : isEditing ? 'Save changes' : 'Add budget'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
