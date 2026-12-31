import type { ApiTransaction, ApiCategory, ApiBudget, ApiMonthlySummary } from './types';
import type { Transaction, CategoryBudget, MonthlyAnalytics, CategoryBreakdown } from '@/lib/types';
import { TransactionType, BudgetPeriod } from '@/lib/types';
import { categoryLook, TINTS } from '@/lib/category-look';

export function mapTransaction(
  t: ApiTransaction,
  categories: ApiCategory[]
): Transaction {
  const category = categories.find((c) => c.id === t.categoryId);
  const categoryName = category?.name || 'Unknown';
  const display = categoryLook(category);

  return {
    id: t.id,
    merchant: t.description,
    icon: display.icon,
    iconColor: display.color,
    category: categoryName,
    categoryId: t.categoryId,
    date: t.date,
    amount: t.amount,
    type: t.type as TransactionType,
    notes: t.notes ?? undefined,
    currency: t.currency,
  };
}

export function mapBudget(
  b: ApiBudget,
  categories: ApiCategory[]
): CategoryBudget {
  const category = categories.find((c) => c.id === b.categoryId);
  const categoryName = b.categoryId ? (category?.name || 'Unknown') : 'All Categories';
  const display = b.categoryId ? categoryLook(category) : { icon: 'account_balance_wallet', color: TINTS.gray };
  const spent = b.currentSpent ?? 0;
  const remaining = b.remainingAmount ?? (b.amount - spent);
  const percentageUsed = b.percentageUsed ?? (b.amount > 0 ? (spent / b.amount) * 100 : 0);

  return {
    id: b.id,
    seriesId: b.seriesId,
    name: b.name,
    category: categoryName,
    categoryId: b.categoryId || 'global',
    icon: display.icon,
    color: display.color,
    budgeted: b.amount,
    spent,
    remaining,
    percentageUsed,
    period: b.period as BudgetPeriod,
    range: { from: b.startDate.slice(0, 10), to: b.endDate.slice(0, 10) },
    hasEnded: b.hasEnded,
    warningThreshold: b.warningThreshold,
    isPaused: b.isPaused,
    isOverBudget: b.isExceeded ?? percentageUsed > 100,
    isNearLimit: b.warningTriggered ?? percentageUsed >= b.warningThreshold,
  };
}

/** Categories by amount, largest first. */
export function mapCategoryAmounts(amounts: Record<string, number>, categories: ApiCategory[]): CategoryBreakdown[] {
  const total = Object.values(amounts).reduce((sum, amount) => sum + amount, 0);
  return Object.entries(amounts)
    .map(([categoryId, amount]) => {
      const category = categories.find((c) => c.id === categoryId);
      return {
        category: category?.name || 'Unknown',
        categoryId,
        amount,
        percentage: total > 0 ? (amount / total) * 100 : 0,
        ...categoryLook(category),
      };
    })
    .sort((a, b) => b.amount - a.amount);
}

export function mapMonthlySummary(
  s: ApiMonthlySummary,
  categories: ApiCategory[]
): MonthlyAnalytics {
  const categoryBreakdown = mapCategoryAmounts(s.spendingByCategory, categories);
  const topCategories = categoryBreakdown.slice(0, 5);

  return {
    periodStart: s.periodStart,
    periodEnd: s.periodEnd,
    totalSpending: s.totalExpense,
    totalIncome: s.totalIncome,
    netSavings: s.netBalance,
    categoryBreakdown,
    topCategories,
  };
}
