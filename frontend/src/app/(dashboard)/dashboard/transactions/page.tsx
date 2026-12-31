'use client';

import { useState, useMemo } from 'react';
import { useSearchParams } from 'next/navigation';
import { TransactionType } from '@/lib/types';
import { useTransactions } from '@/lib/hooks/use-transactions';
import { useDebouncedValue } from '@/lib/hooks/use-debounced-value';
import { useCategories } from '@/lib/hooks/use-categories';
import { mapTransaction } from '@/lib/api/mappers';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Icon from '@/components/ui/Icon';
import PageHeader from '@/components/ui/PageHeader';
import { SkeletonRows } from '@/components/ui/Skeleton';
import LoadError from '@/components/ui/LoadError';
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

  const search = useDebouncedValue(searchQuery.trim());

  const apiParams = useMemo(() => ({
    pageNumber,
    pageSize: 50,
    ...(selectedCategory !== 'all' && { categoryId: selectedCategory }),
    ...(selectedType !== 'all' && { type: selectedType }),
    ...(search && { search }),
  }), [pageNumber, selectedCategory, selectedType, search]);

  const query = useTransactions(apiParams);
  const { data: transactionsData, isLoading, isPlaceholderData } = query;
  const categoriesQuery = useCategories();
  const categories = useMemo(() => categoriesQuery.data ?? [], [categoriesQuery.data]);

  // Map API transactions to display type
  const mappedTransactions = useMemo(() => {
    if (!transactionsData?.items) return [];
    return transactionsData.items.map((t) => mapTransaction(t, categories));
  }, [transactionsData, categories]);

  // Deleting the last row of the last page leaves that page empty
  const totalPages = Math.max(1, transactionsData?.totalPages ?? 1);
  if (transactionsData && !isPlaceholderData && pageNumber > totalPages) setPageNumber(totalPages);

  const failed = !isLoading && !transactionsData;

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

      {!failed && (
        <TransactionSummaryCards
          totalIncome={transactionsData?.totalIncome ?? 0}
          totalExpenses={transactionsData?.totalExpense ?? 0}
          netBalance={(transactionsData?.totalIncome ?? 0) - (transactionsData?.totalExpense ?? 0)}
          otherCurrencies={transactionsData?.otherCurrencies ?? 0}
          loading={isLoading}
        />
      )}

      {/* Filters */}
      <TransactionFilters
        searchQuery={searchQuery}
        onSearchChange={(value) => { setSearchQuery(value); setPageNumber(1); }}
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

      {failed && (
        <Card>
          <LoadError title="Transactions could not be loaded" query={query} />
        </Card>
      )}

      {categoriesQuery.isError && !categoriesQuery.data && (
        <Card className="mb-4">
          <LoadError title="Categories could not be loaded" query={categoriesQuery} />
        </Card>
      )}

      {/* Transactions List */}
      {transactionsData && (
        <TransactionList
          transactions={mappedTransactions}
          totalCount={transactionsData.totalCount}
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
