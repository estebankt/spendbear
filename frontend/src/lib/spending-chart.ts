import { addDays, daysIn, type DateRange } from './dates';

export type Grouping = 'day' | 'week' | 'month';

export interface SpendingBar extends DateRange {
  amount: number;
}

/** The groupings that give a readable number of bars, the best one first. */
export function groupingsFor(range: DateRange): Grouping[] {
  const days = daysIn(range);
  if (days <= 14) return ['day'];
  if (days <= 31) return ['day', 'week'];
  if (days <= 92) return ['week', 'day', 'month'];
  if (days <= 366) return ['month', 'week'];
  return ['month'];
}

/** First day of the group that holds a date. Weeks start on Monday. */
function groupStart(date: string, grouping: Grouping): string {
  if (grouping === 'month') return `${date.slice(0, 8)}01`;
  if (grouping === 'week') return addDays(date, -((new Date(`${date}T00:00:00Z`).getUTCDay() + 6) % 7));
  return date;
}

/** One bar per day, week or month, also for those without spending. The first and last can be cut short. */
export function spendingBars(range: DateRange, daily: { date: string; amount: number }[], grouping: Grouping): SpendingBar[] {
  const bars = new Map<string, SpendingBar>();
  for (let date = range.from; date <= range.to; date = addDays(date, 1)) {
    const key = groupStart(date, grouping);
    const bar = bars.get(key);
    if (bar) bar.to = date;
    else bars.set(key, { from: date, to: date, amount: 0 });
  }
  for (const { date, amount } of daily) bars.get(groupStart(date, grouping))!.amount += amount;
  return [...bars.values()];
}
