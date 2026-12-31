import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage } from '@/lib/api/client';
import { statementImportApi } from '@/lib/api/endpoints';
import type { ImportStatus, UpdateParsedTransactionsInput } from '@/lib/api/types';

const isParsing = (status?: ImportStatus) => status === 'Uploading' || status === 'Parsing';

export function useStatementImports(enabled = true) {
  return useQuery({
    queryKey: ['statement-imports'],
    queryFn: statementImportApi.list,
    enabled,
    staleTime: 0,
    refetchInterval: (query) => (query.state.data?.some((item) => isParsing(item.status)) ? 3000 : false),
  });
}

/** Asks again every 2 seconds while the statement is being read. */
export function useStatementImport(id: string | null) {
  return useQuery({
    queryKey: ['statement-import', id],
    queryFn: () => statementImportApi.get(id!),
    enabled: !!id,
    staleTime: 0,
    refetchInterval: (query) => (isParsing(query.state.data?.status) ? 2000 : false),
  });
}

export function useUploadStatement() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (file: File) => statementImportApi.upload(file),
    onSuccess: (upload) => {
      queryClient.setQueryData(['statement-import', upload.id], upload);
      queryClient.invalidateQueries({ queryKey: ['statement-imports'] });
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to upload statement'));
    },
  });
}

export function useRetryImport() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => statementImportApi.retry(id),
    onSuccess: (upload) => {
      queryClient.setQueryData(['statement-import', upload.id], upload);
      queryClient.invalidateQueries({ queryKey: ['statement-imports'] });
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to try again'));
    },
  });
}

/** Saves the customer's changes and imports the ticked rows. */
export function useConfirmImport() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({ id, updates }: { id: string } & UpdateParsedTransactionsInput) => {
      if (updates.length > 0) await statementImportApi.updateRows(id, { updates });
      await statementImportApi.confirm(id);
    },
    onSuccess: () => {
      const refresh = () => {
        for (const key of ['statement-imports', 'transactions', 'analytics', 'budgets']) {
          queryClient.invalidateQueries({ queryKey: [key] });
        }
      };
      refresh();
      // The API adds the transactions and updates the totals a moment after it answers
      setTimeout(refresh, 2000);
      setTimeout(refresh, 6000);
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to import transactions'));
    },
  });
}

export function useCancelImport() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => statementImportApi.cancel(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['statement-imports'] });
    },
    onError: () => {
      toast.error('Failed to cancel import');
    },
  });
}
