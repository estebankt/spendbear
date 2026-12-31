/**
 * Transaction and budget dates are calendar dates, not moments in time. The API
 * marks them as UTC and groups months by that UTC date, so they are read and
 * written as they stand. Converting them to the browser's time zone would show
 * "Dec 1" as "Nov 30" in the Americas.
 *
 * Real moments, such as when a notification was created, use `formatDate`.
 */

/** The user's own date and time now, as a `datetime-local` value: "2026-12-30T21:15". */
export function nowForInput(now: Date = new Date()): string {
  return new Date(now.getTime() - now.getTimezoneOffset() * 60_000).toISOString().slice(0, 16);
}

/** The user's own date today, as a `date` value: "2026-12-30". */
export function todayForInput(now: Date = new Date()): string {
  return nowForInput(now).slice(0, 10);
}

/** Two calendar dates such as "2026-12-01", both included. */
export interface DateRange {
  from: string;
  to: string;
}

const DAY = 86_400_000;
const toTime = (date: string) => Date.parse(`${date}T00:00:00Z`);
const toDate = (time: number) => new Date(time).toISOString().slice(0, 10);

export const addDays = (date: string, days: number) => toDate(toTime(date) + days * DAY);

/** How many days a range has, counting both ends. */
export const daysIn = ({ from, to }: DateRange) => Math.round((toTime(to) - toTime(from)) / DAY) + 1;

/** Whether text from the address bar is a real date. */
export function isCalendarDate(value: string | null): value is string {
  return !!value && /^\d{4}-\d{2}-\d{2}$/.test(value) && !Number.isNaN(toTime(value)) && toDate(toTime(value)) === value;
}

/** The ranges offered next to the calendar. None goes past today. */
export function rangePresets(today: string = todayForInput()): (DateRange & { label: string })[] {
  const [year, month] = today.split('-').map(Number);
  const firstOfMonth = `${today.slice(0, 8)}01`;
  return [
    { label: 'This month', from: firstOfMonth, to: today },
    { label: 'Last month', from: toDate(Date.UTC(year, month - 2, 1)), to: addDays(firstOfMonth, -1) },
    { label: 'Last 30 days', from: addDays(today, -29), to: today },
    { label: 'Last 90 days', from: addDays(today, -89), to: today },
    { label: 'This year', from: `${year}-01-01`, to: today },
  ];
}

/** "Dec 1 – 10, 2026", or with both years when they differ. */
export function formatRange({ from, to }: DateRange): string {
  return new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', year: 'numeric', timeZone: 'UTC' })
    .formatRange(toTime(from), toTime(to));
}

/**
 * The day whose budgets to show for a month: today in the current month, otherwise the
 * month's last day. Noon keeps it inside the day.
 */
export function budgetDateForMonth(year: number, month: number, now: Date = new Date()): string {
  const today = todayForInput(now);
  const lastDay = new Date(Date.UTC(year, month, 0)).toISOString().slice(0, 10);
  const day = lastDay.slice(0, 7) === today.slice(0, 7) ? today : lastDay;
  return `${day}T12:00:00Z`;
}

/** An API date as a `datetime-local` value, unshifted. */
export function toInputDateTime(apiDate: string): string {
  return apiDate.slice(0, 16);
}

/** A `datetime-local` value as an API date, unshifted. */
export function fromInputDateTime(value: string): string {
  return new Date(`${value}Z`).toISOString();
}

/** Formats an API date as the calendar date it holds. */
export function formatCalendarDate(apiDate: string, options?: Intl.DateTimeFormatOptions): string {
  return new Date(apiDate).toLocaleDateString('en-US', { ...options, timeZone: 'UTC' });
}
