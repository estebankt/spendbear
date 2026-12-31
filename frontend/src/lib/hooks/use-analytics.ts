import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { analyticsApi } from '@/lib/api/endpoints';
import type { DateRange } from '@/lib/dates';

export function useMonthlyAnalytics(year: number, month: number) {
  return useQuery({
    queryKey: ['analytics', 'monthly', year, month],
    queryFn: () => analyticsApi.monthlySummary(year, month),
    enabled: year > 0 && month > 0,
  });
}

export function useRangeAnalytics(range: DateRange) {
  return useQuery({
    queryKey: ['analytics', 'range', range.from, range.to],
    queryFn: () => analyticsApi.rangeSummary(range),
    placeholderData: keepPreviousData, // The old figures stay visible while the new ones load
  });
}
