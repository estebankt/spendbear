import { LedgerTable } from '@/components/ledger/LedgerTable';
import Card from '@/components/ui/Card';
import IconButton from '@/components/ui/IconButton';
import StateMessage from '@/components/ui/StateMessage';
import { Transaction } from '@/lib/types';
import TransactionRow from './TransactionRow';

interface TransactionListProps {
  transactions: Transaction[];
  pageNumber?: number;
  totalPages?: number;
  onPageChange?: (page: number) => void;
  onEdit?: (transaction: Transaction) => void;
}

export default function TransactionList({
  transactions,
  pageNumber = 1,
  totalPages = 1,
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
          {transactions.map((transaction) => (
            <TransactionRow key={transaction.id} transaction={transaction} onEdit={onEdit} />
          ))}
        </LedgerTable>
      )}

      {/* Kept when a page is empty, so a search with no matches here can move on to the next page */}
      {(transactions.length > 0 || totalPages > 1) && (
        <div className="flex h-11 items-center justify-between border-t pl-card pr-2">
          <p className="text-xs text-muted">
            Page {pageNumber} of {totalPages}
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
