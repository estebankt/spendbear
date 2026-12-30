/**
 * Combines class names, filtering out falsy values
 */
export function cn(...classes: (string | undefined | null | false)[]): string {
  return classes.filter(Boolean).join(' ');
}

/**
 * Formats a number as USD currency
 */
export function formatCurrency(amount: number): string {
  return new Intl.NumberFormat('en-US', {
    style: 'currency',
    currency: 'USD',
  }).format(amount);
}

/**
 * Formats an amount with its direction, e.g. "+$20.00" or "−$20.00".
 * Uses a true minus sign because it is as wide as the plus, so columns line up.
 */
export function formatSigned(amount: number, isIncome: boolean): string {
  return `${isIncome ? '+' : '\u2212'}${formatCurrency(amount)}`;
}

/**
 * Formats a date as a readable string
 */
export function formatDate(date: Date | string): string {
  const dateObj = typeof date === 'string' ? new Date(date) : date;
  return new Intl.DateTimeFormat('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  }).format(dateObj);
}

/**
 * Gets the first name from a full name
 */
export function getFirstName(fullName: string): string {
  return fullName.split(' ')[0];
}
