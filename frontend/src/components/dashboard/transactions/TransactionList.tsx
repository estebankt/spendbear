import { AnimatePresence } from 'motion/react';
import { LedgerTable } from '@/components/ledger/LedgerTable';
import Card from '@/components/ui/Card';
import IconButton from '@/components/ui/IconButton';
import StateMessage from '@/components/ui/StateMessage';
import { Transaction } from '@/lib/types';
import TransactionRow from './TransactionRow';

interface TransactionListProps {
  transactions: Transaction[];
  /** Changes with the filters and the page. Rows only fade when one is added or removed */
  listKey: string;
  pageNumber?: number;
  totalPages?: number;
  totalCount: number;
  onPageChange?: (page: number) => void;
  onEdit?: (transaction: Transaction) => void;
}

export default function TransactionList({
  transactions,
  listKey,
  pageNumber = 1,
  totalPages = 1,
  totalCount,
  onPageChange,
  onEdit,
}: TransactionListProps) {
  return (
    <Card>
      {transactions.length === 0 ? (
        <StateMessage
          kind="empty"
          title="No transactions found"
          description="Change the filters, or add a transaction."
        />
      ) : (
        <LedgerTable actions>
          <AnimatePresence key={listKey} initial={false}>
            {transactions.map((transaction) => (
              <TransactionRow key={transaction.id} transaction={transaction} onEdit={onEdit} />
            ))}
          </AnimatePresence>
        </LedgerTable>
      )}

      {transactions.length > 0 && (
        <div className="flex h-11 items-center justify-between border-t pl-card pr-2">
          <p className="text-xs text-muted">
            {totalCount} {totalCount === 1 ? 'transaction' : 'transactions'}, page {pageNumber} of {totalPages}
          </p>
          <div className="flex">
            <IconButton
              icon="chevron_left"
              label="Previous page"
              onClick={() => onPageChange?.(pageNumber - 1)}
              disabled={pageNumber <= 1}
            />
            <IconButton
              icon="chevron_right"
              label="Next page"
              onClick={() => onPageChange?.(pageNumber + 1)}
              disabled={pageNumber >= totalPages}
            />
          </div>
        </div>
      )}
    </Card>
  );
}
