import { mapBudget, mapMonthlySummary, mapTransaction } from '@/lib/api/mappers';
import type { ApiBudget, ApiCategory, ApiTransaction } from '@/lib/api/types';

/**
 * Invented records for the landing page, in the same shape the API returns.
 * They go through the app's own mappers, so the preview shows what the app would.
 * Every total is calculated from these rows.
 */

type Row = [day: number, description: string, category: string, amount: number];

const INCOME = 'Salary';

const SAMPLE: { name: string; month: number; rows: Row[] }[] = [
  {
    name: 'September',
    month: 9,
    rows: [
      [28, 'Corner Market', 'Groceries', 71.36],
      [26, 'Paycheck', INCOME, 1840],
      [22, 'City Power', 'Utilities', 64.18],
      [19, 'Noodle House', 'Dining Out', 27.5],
      [15, 'Corner Market', 'Groceries', 88.02],
      [12, 'Paycheck', INCOME, 1840],
      [10, 'Monthly metro pass', 'Public Transit', 65],
      [6, 'Streaming plan', 'Subscriptions', 15.99],
      [1, 'Rent', 'Rent/Mortgage', 1250],
    ],
  },
  {
    name: 'October',
    month: 10,
    rows: [
      [30, 'Taqueria Sol', 'Dining Out', 34.2],
      [27, 'Corner Market', 'Groceries', 92.47],
      [24, 'Paycheck', INCOME, 1840],
      [21, 'Train to the coast', 'Travel', 148.6],
      [18, 'City Power', 'Utilities', 71.05],
      [13, 'Corner Market', 'Groceries', 83.9],
      [10, 'Paycheck', INCOME, 1840],
      [8, 'Monthly metro pass', 'Public Transit', 65],
      [6, 'Streaming plan', 'Subscriptions', 15.99],
      [1, 'Rent', 'Rent/Mortgage', 1250],
    ],
  },
  {
    name: 'November',
    month: 11,
    rows: [
      [28, 'Birthday dinner', 'Dining Out', 96.4],
      [25, 'Corner Market', 'Groceries', 104.75],
      [21, 'Paycheck', INCOME, 1840],
      [19, 'City Power', 'Utilities', 88.31],
      [16, 'Noodle House', 'Dining Out', 31.25],
      [12, 'Corner Market', 'Groceries', 79.6],
      [9, 'Monthly metro pass', 'Public Transit', 65],
      [7, 'Paycheck', INCOME, 1840],
      [6, 'Streaming plan', 'Subscriptions', 15.99],
      [1, 'Rent', 'Rent/Mortgage', 1250],
    ],
  },
];

const categories: ApiCategory[] = [...new Set(SAMPLE.flatMap((m) => m.rows.map((r) => r[2])))].map(
  (name) => ({ id: name, name, isSystemCategory: true })
);

function sumByCategory(rows: ApiTransaction[]): Record<string, number> {
  const totals: Record<string, number> = {};
  for (const row of rows) totals[row.categoryId] = (totals[row.categoryId] ?? 0) + row.amount;
  return totals;
}

const sum = (rows: ApiTransaction[]) => rows.reduce((total, row) => total + row.amount, 0);

export const sampleMonths = SAMPLE.map(({ name, month, rows }) => {
  const transactions: ApiTransaction[] = rows.map(([day, description, category, amount], i) => ({
    id: `${month}-${i}`,
    amount,
    currency: 'USD',
    // No time zone, so server and browser print the same day
    date: `2026-${String(month).padStart(2, '0')}-${String(day).padStart(2, '0')}T12:00:00Z`,
    description,
    categoryId: category,
    type: category === INCOME ? 'Income' : 'Expense',
  }));
  const income = transactions.filter((t) => t.type === 'Income');
  const expenses = transactions.filter((t) => t.type === 'Expense');

  return {
    name,
    transactions: transactions.map((t) => mapTransaction(t, categories)),
    summary: mapMonthlySummary(
      {
        periodStart: '',
        periodEnd: '',
        totalIncome: sum(income),
        totalExpense: sum(expenses),
        netBalance: sum(income) - sum(expenses),
        spendingByCategory: sumByCategory(expenses),
        incomeByCategory: sumByCategory(income),
      },
      categories
    ),
  };
});

export const latestMonth = sampleMonths[sampleMonths.length - 1];

const LIMITS: [category: string, amount: number][] = [
  ['Dining Out', 110],
  ['Groceries', 220],
  ['Utilities', 120],
];

export const sampleBudgets = LIMITS.map(([category, amount]) => {
  const spent = latestMonth.summary.categoryBreakdown.find((c) => c.categoryId === category)?.amount ?? 0;
  const percentageUsed = (spent / amount) * 100;
  const budget: ApiBudget = {
    id: category,
    seriesId: category,
    name: category,
    amount,
    currency: 'USD',
    period: 'Monthly',
    startDate: '',
    endDate: '',
    categoryId: category,
    currentSpent: spent,
    remainingAmount: amount - spent,
    percentageUsed,
    warningThreshold: 80,
    alertLevels: [80],
    isPaused: false,
    hasEnded: false,
    isExceeded: percentageUsed > 100,
    warningTriggered: percentageUsed >= 80,
  };
  return mapBudget(budget, categories);
});
