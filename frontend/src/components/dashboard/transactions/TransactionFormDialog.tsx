'use client';

import { AnimatePresence } from 'motion/react';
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

interface TransactionFormDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  transaction: ApiTransaction | null; // null = create, non-null = edit
}

export default function TransactionFormDialog({ open, onOpenChange, transaction }: TransactionFormDialogProps) {
  // Mounted only while open, so each time starts with the right values. Don't use react-hook-form's
  // `reset` for that: with React's compiler on, the form then ignores what the customer types.
  return (
    <AnimatePresence>
      {open && (
        <TransactionForm key={transaction?.id ?? 'new'} transaction={transaction} onClose={() => onOpenChange(false)} />
      )}
    </AnimatePresence>
  );
}

function TransactionForm({ transaction, onClose }: { transaction: ApiTransaction | null; onClose: () => void }) {
  const { data: categories = [] } = useCategories();
  const createMutation = useCreateTransaction();
  const updateMutation = useUpdateTransaction();

  const isEditing = !!transaction;

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<CreateTransactionInput>({
    resolver: zodResolver(createTransactionSchema),
    defaultValues: transaction
      ? {
          amount: transaction.amount,
          currency: 'USD',
          date: toInputDateTime(transaction.date),
          description: transaction.description,
          notes: transaction.notes ?? '',
          categoryId: transaction.categoryId,
          type: transaction.type as CreateTransactionInput['type'],
        }
      : { amount: 0, currency: 'USD', date: nowForInput(), description: '', notes: '', categoryId: '', type: 'Expense' },
  });

  const onSubmit = (data: CreateTransactionInput) => {
    const payload = {
      ...data,
      date: fromInputDateTime(data.date),
    };

    if (isEditing) {
      updateMutation.mutate(
        { id: transaction.id, input: payload },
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
    <Dialog title={isEditing ? 'Edit transaction' : 'New transaction'} onClose={onClose}>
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

          {transaction && transaction.currency.toUpperCase() !== 'USD' && (
            <p className="text-xs text-warning">
              This was saved in {transaction.currency}. SpendBear only supports US dollars for now, so enter the
              amount in dollars before saving.
            </p>
          )}

          <Field label="Amount" error={errors.amount?.message}>
            <input
              type="number"
              step="0.01"
              inputMode="decimal"
              {...register('amount', { valueAsNumber: true })}
              data-autofocus={isEditing ? undefined : ''}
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

          <Field label="Notes" hint="(optional)" error={errors.notes?.message}>
            <textarea rows={2} {...register('notes')} className="field h-auto py-2" />
          </Field>
        </div>

        <div className="flex justify-end gap-2 border-t px-card py-3">
          <Button variant="secondary" size="sm" onClick={onClose}>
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
