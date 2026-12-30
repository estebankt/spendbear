'use client';

import { useState, useMemo } from 'react';
import { useSearchParams } from 'next/navigation';
import { TransactionType } from '@/lib/types';
import { useTransactions } from '@/lib/hooks/use-transactions';
import { useCategories } from '@/lib/hooks/use-categories';
import { mapTransaction } from '@/lib/api/mappers';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Icon from '@/components/ui/Icon';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';
import TransactionSummaryCards from '@/components/dashboard/transactions/TransactionSummaryCards';
import TransactionFilters from '@/components/dashboard/transactions/TransactionFilters';
import TransactionList from '@/components/dashboard/transactions/TransactionList';
import TransactionFormDialog from '@/components/dashboard/transactions/TransactionFormDialog';
import StatementImportDialog from '@/components/dashboard/transactions/StatementImportDialog';
import type { ApiTransaction } from '@/lib/api/types';

export default function TransactionsPage() {
  // Filter states
  const [searchQuery, setSearchQuery] = useState('');
  const [selectedCategory, setSelectedCategory] = useState('all');
  const [selectedType, setSelectedType] = useState<TransactionType | 'all'>('all');
  const [pageNumber, setPageNumber] = useState(1);

  // Form dialog state. The dashboard's "Add transaction" button links here with ?new=1
  const searchParams = useSearchParams();
  const [formOpen, setFormOpen] = useState(searchParams.get('new') === '1');
  const [editingTransaction, setEditingTransaction] = useState<ApiTransaction | null>(null);
  const [importOpen, setImportOpen] = useState(false);

  // Build API params (server-side filtering for category and type)
  const apiParams = useMemo(() => ({
    pageNumber,
    pageSize: 50,
    ...(selectedCategory !== 'all' && { categoryId: selectedCategory }),
    ...(selectedType !== 'all' && { type: selectedType }),
  }), [pageNumber, selectedCategory, selectedType]);

  const { data: transactionsData, isLoading, isError } = useTransactions(apiParams);
  const { data: categories = [] } = useCategories();

  // Map API transactions to display type
  const mappedTransactions = useMemo(() => {
    if (!transactionsData?.items) return [];
    return transactionsData.items.map((t) => mapTransaction(t, categories));
  }, [transactionsData, categories]);

  // Client-side search filter (backend doesn't support text search)
  const filteredTransactions = useMemo(() => {
    if (!searchQuery) return mappedTransactions;
    return mappedTransactions.filter((transaction) =>
      transaction.merchant.toLowerCase().includes(searchQuery.toLowerCase()) ||
      transaction.description?.toLowerCase().includes(searchQuery.toLowerCase())
    );
  }, [mappedTransactions, searchQuery]);

  // Calculate summary totals from filtered transactions
  const summary = useMemo(() => {
    const totalIncome = filteredTransactions
      .filter((t) => t.type === TransactionType.Income)
      .reduce((sum, t) => sum + t.amount, 0);

    const totalExpenses = filteredTransactions
      .filter((t) => t.type === TransactionType.Expense)
      .reduce((sum, t) => sum + t.amount, 0);

    return {
      totalIncome,
      totalExpenses,
      netBalance: totalIncome - totalExpenses,
    };
  }, [filteredTransactions]);

  const totalPages = transactionsData?.totalPages ?? 1;

  return (
    <div className="mx-auto max-w-7xl">
      <PageHeader title="Transactions">
        <Button variant="secondary" size="sm" onClick={() => setImportOpen(true)}>
          <Icon name="upload" />
          Import PDF
        </Button>
        <Button size="sm" onClick={() => { setEditingTransaction(null); setFormOpen(true); }}>
          <Icon name="add" />
          Add transaction
        </Button>
      </PageHeader>

      {!isError && (
        <TransactionSummaryCards
          totalIncome={summary.totalIncome}
          totalExpenses={summary.totalExpenses}
          netBalance={summary.netBalance}
          loading={isLoading}
        />
      )}

      {/* Filters */}
      <TransactionFilters
        searchQuery={searchQuery}
        onSearchChange={setSearchQuery}
        selectedCategory={selectedCategory}
        onCategoryChange={(cat) => { setSelectedCategory(cat); setPageNumber(1); }}
        selectedType={selectedType}
        onTypeChange={(type) => { setSelectedType(type); setPageNumber(1); }}
      />

      {/* Loading/Error States */}
      {isLoading && (
        <Card>
          <SkeletonRows rows={10} label="Loading transactions" />
        </Card>
      )}

      {isError && (
        <Card>
          <StateMessage kind="error" title="Transactions could not be loaded" description="Reload the page to try again." />
        </Card>
      )}

      {/* Transactions List */}
      {!isLoading && !isError && (
        <TransactionList
          transactions={filteredTransactions}
          pageNumber={pageNumber}
          totalPages={totalPages}
          onPageChange={setPageNumber}
          onEdit={(t) => {
            // Find the raw API transaction to edit
            const raw = transactionsData?.items.find((item) => item.id === t.id);
            if (raw) {
              setEditingTransaction(raw);
              setFormOpen(true);
            }
          }}
        />
      )}

      {/* Transaction Form Dialog */}
      <TransactionFormDialog
        open={formOpen}
        onOpenChange={setFormOpen}
        transaction={editingTransaction}
      />

      {/* Statement Import Dialog */}
      <StatementImportDialog
        open={importOpen}
        onOpenChange={setImportOpen}
      />
    </div>
  );
}
