import { useQuery, useMutation, useQueryClient } from '@tanstack/react-query';
import { toast } from 'sonner';
import { apiErrorMessage } from '@/lib/api/client';
import { categoryApi } from '@/lib/api/endpoints';
import type { CategoryInput } from '@/lib/api/schemas';
import { refreshMoney } from './refresh-money';

export function useCategories() {
  return useQuery({
    queryKey: ['categories'],
    queryFn: categoryApi.list,
  });
}

/** Creates a category, or changes the one with this id. */
export function useSaveCategory() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: async ({ id, input }: { id?: string; input: CategoryInput }) => {
      if (id) await categoryApi.update(id, input);
      else await categoryApi.create(input);
    },
    onSuccess: (_, { id }) => {
      toast.success(id ? 'Category updated' : 'Category created');
      return queryClient.invalidateQueries({ queryKey: ['categories'] });
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to save the category'));
    },
  });
}

export function useDeleteCategory() {
  const queryClient = useQueryClient();

  return useMutation({
    mutationFn: ({ id, moveTo }: { id: string; moveTo: string }) => categoryApi.delete(id, moveTo),
    onSuccess: () => {
      refreshMoney(queryClient);
      toast.success('Category deleted');
      return queryClient.invalidateQueries({ queryKey: ['categories'] });
    },
    onError: (error) => {
      toast.error(apiErrorMessage(error, 'Failed to delete the category'));
    },
  });
}
