import { keepPreviousData, useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage } from '@/lib/api/client';
import { todayForInput } from '@/lib/dates';
import { saveFile } from '@/lib/save-file';
import { refreshMoney } from './refresh-money';
import { transactionApi } from '@/lib/api/endpoints';
import type { TransactionListParams } from '@/lib/api/types';
import type { CreateTransactionInput, UpdateTransactionInput } from '@/lib/api/schemas';

export function useTransactions(params?: TransactionListParams) {
  return useQuery({
    queryKey: ['transactions', params],
    queryFn: () => transactionApi.list(params),
    placeholderData: keepPreviousData, // The list stays visible while a search or page loads
  });
}

export function useExportTransactions() {
  return useMutation({
    mutationFn: (params: TransactionListParams) => transactionApi.exportCsv(params),
    onSuccess: (file) => saveFile(file, `spendbear-transactions-${todayForInput()}.csv`),
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to download the transactions'));
    },
  });
}

export function useCreateTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: CreateTransactionInput) => transactionApi.create(input),
    onSuccess: () => {
      refreshMoney(queryClient);
      toast.success('Transaction created');
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to create transaction'));
    },
  });
}

export function useUpdateTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, input }: { id: string; input: UpdateTransactionInput }) =>
      transactionApi.update(id, input),
    onSuccess: () => {
      refreshMoney(queryClient);
      toast.success('Transaction updated');
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to update transaction'));
    },
  });
}

export function useDeleteTransaction() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => transactionApi.delete(id),
    onSuccess: () => {
      refreshMoney(queryClient);
      toast.success('Transaction deleted');
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to delete transaction'));
    },
  });
}
