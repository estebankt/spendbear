'use client';

import { useMemo } from 'react';
import { LedgerRow, LedgerTable } from '@/components/ledger/LedgerTable';
import Card from '@/components/ui/Card';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
import StateMessage from '@/components/ui/StateMessage';
import { useTransactions } from '@/lib/hooks/use-transactions';
import { useCategories } from '@/lib/hooks/use-categories';
import { mapTransaction } from '@/lib/api/mappers';

export default function RecentTransactions() {
  const query = useTransactions({ pageSize: 5 });
  const { data: transactionsData, isLoading } = query;
  const { data: categories = [] } = useCategories();

  const transactions = useMemo(() => {
    if (!transactionsData?.items) return [];
    return transactionsData.items.map((t) => mapTransaction(t, categories));
  }, [transactionsData, categories]);

  return (
    <Card
      title="Recent transactions"
      action={{ href: '/dashboard/transactions', label: 'View all' }}
    >
      {isLoading ? (
        <SkeletonRows label="Loading recent transactions" />
      ) : !transactionsData ? (
        <LoadError title="Transactions could not be loaded" query={query} />
      ) : transactions.length === 0 ? (
        <StateMessage
          kind="empty"
          title="No transactions yet"
          description="Add one by hand, or import a PDF statement from the Transactions page."
        />
      ) : (
        <LedgerTable>
          {transactions.map((transaction) => (
            <LedgerRow key={transaction.id} transaction={transaction} />
          ))}
        </LedgerTable>
      )}
    </Card>
  );
}
