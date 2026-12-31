import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage } from '@/lib/api/client';
import { notificationApi } from '@/lib/api/endpoints';
import type { NotificationListParams } from '@/lib/api/types';

export function useNotifications(params?: NotificationListParams, enabled = true) {
  return useQuery({
    queryKey: ['notifications', params],
    queryFn: () => notificationApi.list(params),
    enabled,
  });
}

/** How many are unread in total. The first page alone can't tell. */
export function useUnreadCount(enabled: boolean) {
  return useQuery({
    queryKey: ['notifications', 'unread-count'],
    queryFn: async () => (await notificationApi.list({ unreadOnly: true, pageSize: 1 })).totalCount,
    enabled,
    refetchInterval: 60_000, // Alerts arrive while the app is open
  });
}

export function useMarkNotificationRead() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: (id: string) => notificationApi.markRead(id),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['notifications'] });
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to mark as read'));
    },
  });
}
