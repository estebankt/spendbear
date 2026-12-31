import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage } from '@/lib/api/client';
import { identityApi } from '@/lib/api/endpoints';
import type { RegisterUserInput } from '@/lib/api/schemas';

export function useCurrentUser() {
  return useQuery({
    queryKey: ['identity', 'me'],
    queryFn: identityApi.me,
  });
}

export function useRegister() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: RegisterUserInput) => identityApi.register(input),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['identity', 'me'] });
    },
  });
}

export function useExportData() {
  return useMutation({
    mutationFn: identityApi.exportData,
    onSuccess: (file) => {
      const url = URL.createObjectURL(file);
      const link = document.createElement('a');
      link.href = url;
      link.download = `spendbear-${new Date().toISOString().slice(0, 10)}.json`;
      link.click();
      URL.revokeObjectURL(url);
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to download your data'));
    },
  });
}

export function useDeleteAccount() {
  return useMutation({
    mutationFn: identityApi.deleteAccount,
    onSuccess: () => {
      // A full page load, so nothing of the account stays in memory
      window.location.assign('/auth/logout');
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to delete your account. Try again.'));
    },
  });
}
