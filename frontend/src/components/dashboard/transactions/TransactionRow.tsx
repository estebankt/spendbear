'use client';

import { LedgerRow } from '@/components/ledger/LedgerTable';
import IconButton from '@/components/ui/IconButton';
import { Transaction } from '@/lib/types';
import { useDeleteTransaction } from '@/lib/hooks/use-transactions';

interface TransactionRowProps {
  transaction: Transaction;
  onEdit?: (transaction: Transaction) => void;
}

export default function TransactionRow({ transaction, onEdit }: TransactionRowProps) {
  const deleteMutation = useDeleteTransaction();

  const handleDelete = () => {
    if (confirm('Delete this transaction?')) {
      deleteMutation.mutate(transaction.id);
    }
  };

  return (
    <LedgerRow
      transaction={transaction}
      showTime
      actions={
        <>
          <IconButton icon="edit" label={`Edit ${transaction.merchant}`} onClick={() => onEdit?.(transaction)} />
          <IconButton
            icon="delete"
            label={`Delete ${transaction.merchant}`}
            onClick={handleDelete}
            disabled={deleteMutation.isPending}
          />
        </>
      }
    />
  );
}
