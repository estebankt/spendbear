'use client';

import { AnimatePresence } from 'motion/react';
import { useState } from 'react';
import { LedgerRow } from '@/components/ledger/LedgerTable';
import ConfirmDialog from '@/components/ui/ConfirmDialog';
import IconButton from '@/components/ui/IconButton';
import { Transaction } from '@/lib/types';
import { useDeleteTransaction } from '@/lib/hooks/use-transactions';
import { formatCurrency } from '@/lib/utils';

interface TransactionRowProps {
  transaction: Transaction;
  onEdit?: (transaction: Transaction) => void;
}

export default function TransactionRow({ transaction, onEdit }: TransactionRowProps) {
  const deleteMutation = useDeleteTransaction();

  const [isDeleting, setIsDeleting] = useState(false);

  return (
    <LedgerRow
      transaction={transaction}
      showTime
      animated
      actions={
        <>
          <IconButton icon="edit" label={`Edit ${transaction.merchant}`} onClick={() => onEdit?.(transaction)} />
          <IconButton
            icon="delete"
            label={`Delete ${transaction.merchant}`}
            onClick={() => setIsDeleting(true)}
          />
          <AnimatePresence>
            {isDeleting && (
              <ConfirmDialog
                title="Delete this transaction?"
                description={`${transaction.merchant}, ${formatCurrency(transaction.amount)}. Totals and budgets are updated too.`}
                busy={deleteMutation.isPending}
                onConfirm={() => deleteMutation.mutate(transaction.id, { onSuccess: () => setIsDeleting(false) })}
                onClose={() => setIsDeleting(false)}
              />
            )}
          </AnimatePresence>
        </>
      }
    />
  );
}
