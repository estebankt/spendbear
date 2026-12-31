'use client';

import { useState, useMemo } from 'react';
import { TransactionType } from '@/lib/types';
import { useExportTransactions, useTransactions } from '@/lib/hooks/use-transactions';
import { useUrlParams } from '@/lib/hooks/use-url-params';
import { isCalendarDate } from '@/lib/dates';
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
import { useImport } from '@/components/providers/ImportProvider';
import type { ApiTransaction } from '@/lib/api/types';

export default function TransactionsPage() {
  // Analytics links here with these set
  const [params, setParams] = useUrlParams();
  const selectedCategory = params.get('category') ?? 'all';
  const selectedType = Object.values(TransactionType).find((type) => type === params.get('type')) ?? 'all';
  const from = params.get('from');
  const to = params.get('to');
  const range = isCalendarDate(from) && isCalendarDate(to) && from <= to ? { from, to } : null;

  const [searchQuery, setSearchQuery] = useState('');
  const [pageNumber, setPageNumber] = useState(1);

  // Form dialog state. The dashboard's "Add transaction" button links here with ?new=1
  const [formOpen, setFormOpen] = useState(params.get('new') === '1');
  const [editingTransaction, setEditingTransaction] = useState<ApiTransaction | null>(null);
  const openImport = useImport();

  const search = useDebouncedValue(searchQuery.trim());

  const filters = {
    ...(selectedCategory !== 'all' && { categoryId: selectedCategory }),
    ...(selectedType !== 'all' && { type: selectedType }),
    ...(range && { startDate: range.from, endDate: range.to }),
    ...(search && { search }),
  };

  const query = useTransactions({ pageNumber, pageSize: 50, ...filters });
  const exportCsv = useExportTransactions();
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

  // The rows on screen belong to the earlier filters until the new ones arrive
  const currentKey = JSON.stringify([filters, pageNumber]);
  const [listKey, setListKey] = useState(currentKey);
  if (!isPlaceholderData && listKey !== currentKey) setListKey(currentKey);

  const failed = !isLoading && !transactionsData;

  return (
    <div className="mx-auto max-w-7xl">
      <PageHeader title="Transactions">
        <Button
          variant="secondary"
          size="sm"
          onClick={() => exportCsv.mutate(filters)}
          disabled={exportCsv.isPending || !transactionsData?.totalCount}
        >
          <Icon name="download" />
          {exportCsv.isPending ? 'Preparing...' : 'CSV'}
        </Button>
        <Button variant="secondary" size="sm" onClick={() => openImport()}>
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
        onCategoryChange={(category) => { setParams({ category: category === 'all' ? null : category }); setPageNumber(1); }}
        selectedType={selectedType}
        onTypeChange={(type) => { setParams({ type: type === 'all' ? null : type }); setPageNumber(1); }}
        range={range}
        onRangeChange={(next) => { setParams({ from: next?.from ?? null, to: next?.to ?? null }); setPageNumber(1); }}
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
          listKey={listKey}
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
    </div>
  );
}
