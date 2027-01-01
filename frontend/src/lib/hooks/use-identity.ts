import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage, errorCode } from '@/lib/api/client';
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
    // Waits for the account, so the button stays busy until the app opens
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['identity', 'me'] }),
  });
}

export const EMAIL_NOT_CONFIRMED = 'User.EmailNotVerified';

/**
 * Creates the account as soon as the email address is confirmed. Asks every 20 seconds and when the
 * customer comes back to the page. Not more often: Auth0 allows a few questions per minute.
 */
export function useRegisterOnceConfirmed(input: RegisterUserInput) {
  const queryClient = useQueryClient();

  return useQuery({
    queryKey: ['identity', 'register-once-confirmed'],
    queryFn: async () => {
      try {
        await identityApi.register(input); // Safe to repeat
      } catch (error) {
        if (errorCode(error) === EMAIL_NOT_CONFIRMED) return false;
        throw error;
      }
      await queryClient.invalidateQueries({ queryKey: ['identity', 'me'] });
      return true;
    },
    staleTime: 5_000,
    refetchInterval: 20_000,
    refetchOnWindowFocus: true,
    retry: false,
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
