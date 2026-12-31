import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage } from '@/lib/api/client';
import { identityApi } from '@/lib/api/endpoints';
import { todayForInput } from '@/lib/dates';
import { saveFile } from '@/lib/save-file';
import type { RegisterUserInput, UpdateProfileInput } from '@/lib/api/schemas';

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

export function useUpdateProfile() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (input: UpdateProfileInput) => identityApi.update(input),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: ['identity', 'me'] });
      toast.success('Name saved');
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to save your name'));
    },
  });
}

export function usePasswordReset() {
  return useMutation({
    mutationFn: identityApi.sendPasswordReset,
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'The email could not be sent. Try again.'));
    },
  });
}

export function useExportData() {
  return useMutation({
    mutationFn: identityApi.exportData,
    onSuccess: (file) => saveFile(file, `spendbear-${todayForInput()}.json`),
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
