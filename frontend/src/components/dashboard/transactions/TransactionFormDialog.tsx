'use client';

import { useEffect, useRef } from 'react';
import { useForm } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { createTransactionSchema, type CreateTransactionInput } from '@/lib/api/schemas';
import { useCreateTransaction, useUpdateTransaction } from '@/lib/hooks/use-transactions';
import { useCategories } from '@/lib/hooks/use-categories';
import { fromInputDateTime, nowForInput, toInputDateTime } from '@/lib/dates';
import Button from '@/components/ui/Button';
import Dialog from '@/components/ui/Dialog';
import Field from '@/components/ui/Field';
import type { ApiTransaction } from '@/lib/api/types';

const EMPTY_DEFAULTS: CreateTransactionInput = {
  amount: 0,
  currency: 'USD',
  date: '',
  description: '',
  categoryId: '',
  type: 'Expense',
};

interface TransactionFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  transaction: ApiTransaction | null; // null = create, non-null = edit
}

export default function TransactionFormDialog({
  open,
  onOpenChange,
  transaction,
}: TransactionFormDialogProps) {
  const { data: categories = [] } = useCategories();
  const createMutation = useCreateTransaction();
  const updateMutation = useUpdateTransaction();

  const isEditing = !!transaction;

  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateTransactionInput>({
    resolver: zodResolver(createTransactionSchema),
    defaultValues: EMPTY_DEFAULTS,
  });

  // Reset form when dialog opens/closes or transaction changes.
  // `reset` is intentionally omitted from deps — it's a stable RHF reference.
  // Including it caused the effect to re-fire on every render (because
  // the inline defaultValues object changed identity each render), which reset
  // the form while the user was filling it out.
  const resetRef = useRef(reset);
  resetRef.current = reset;

  useEffect(() => {
    if (!open) return;
    if (transaction) {
      resetRef.current({
        amount: transaction.amount,
        currency: transaction.currency,
        date: toInputDateTime(transaction.date),
        description: transaction.description,
        categoryId: transaction.categoryId,
        type: transaction.type as 'Income' | 'Expense',
      });
    } else {
      resetRef.current({
        ...EMPTY_DEFAULTS,
        date: nowForInput(),
      });
    }
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, transaction]);

  const onSubmit = (data: CreateTransactionInput) => {
    const payload = {
      ...data,
      date: fromInputDateTime(data.date),
    };

    if (isEditing) {
      updateMutation.mutate(
        { id: transaction.id, input: payload },
        { onSuccess: () => onOpenChange(false) }
      );
    } else {
      createMutation.mutate(payload, {
        onSuccess: () => onOpenChange(false),
      });
    }
  };

  const isPending = createMutation.isPending || updateMutation.isPending;

  if (!open) return null;

  return (
    <Dialog title={isEditing ? 'Edit transaction' : 'New transaction'} onClose={() => onOpenChange(false)}>
      <form onSubmit={handleSubmit(onSubmit)} className="flex min-h-0 flex-col">
        <div className="space-y-3 overflow-y-auto p-card">
          <fieldset>
            <legend className="mb-1 text-xs font-medium text-ink">Type</legend>
            <div className="grid h-9 grid-cols-2 divide-x overflow-hidden rounded-control border border-control text-sm has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent">
              {(['Expense', 'Income'] as const).map((type) => (
                <label
                  key={type}
                  className="flex cursor-pointer items-center justify-center text-muted transition-colors has-checked:bg-accent has-checked:font-medium has-checked:text-on-accent"
                >
                  <input type="radio" value={type} {...register('type')} className="sr-only" />
                  {type}
                </label>
              ))}
            </div>
          </fieldset>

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

          <Field label="Description" error={errors.description?.message}>
            <input type="text" {...register('description')} className="field" placeholder="What was this for?" />
          </Field>

          <Field label="Category" error={errors.categoryId?.message}>
            <select {...register('categoryId')} className="field">
              <option value="">Select a category</option>
              {categories.map((cat) => (
                <option key={cat.id} value={cat.id}>
                  {cat.name}
                </option>
              ))}
            </select>
          </Field>

          <Field label="Date" error={errors.date?.message}>
            <input type="datetime-local" {...register('date')} className="field" />
          </Field>
        </div>

        <div className="flex justify-end gap-2 border-t px-card py-3">
          <Button variant="secondary" size="sm" onClick={() => onOpenChange(false)}>
            Cancel
          </Button>
          <Button type="submit" size="sm" disabled={isPending}>
            {isPending ? 'Saving...' : isEditing ? 'Save changes' : 'Add transaction'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
