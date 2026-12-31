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
