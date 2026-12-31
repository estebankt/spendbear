import { daysIn, type DateRange } from './dates';
import type { CategoryBudget } from './types';

export interface BudgetInMonth {
  /** The period that stands for the budget in this month */
  main: CategoryBudget;
  /** Its other periods that share a day with the month, newest first */
  others: CategoryBudget[];
}

const contains = ({ from, to }: DateRange, day: string) => from <= day && day <= to;

const daysShared = (a: DateRange, b: DateRange) =>
  daysIn({ from: a.from > b.from ? a.from : b.from, to: a.to < b.to ? a.to : b.to });

/**
 * One entry per budget, however many of its periods fall in the month. In the current month the
 * running period leads, or the next one if the budget has yet to start. A budget that was deleted
 * has neither, and only shows in the months before. In those, the period with the most days in the
 * month leads: a budget from Nov 30 to Dec 29 belongs to December.
 */
export function budgetsInMonth(periods: CategoryBudget[], month: DateRange, today: string): BudgetInMonth[] {
  const newestFirst = [...periods].sort((a, b) => b.range.from.localeCompare(a.range.from));

  return [...new Set(newestFirst.map((period) => period.seriesId))].flatMap((seriesId) => {
    const own = newestFirst.filter((period) => period.seriesId === seriesId);
    const main = contains(month, today)
      ? own.find((period) => contains(period.range, today)) ?? own.findLast((period) => period.range.from > today)
      : own.reduce((best, period) => (daysShared(period.range, month) > daysShared(best.range, month) ? period : best));

    return main ? [{ main, others: own.filter((period) => period !== main) }] : [];
  });
}
