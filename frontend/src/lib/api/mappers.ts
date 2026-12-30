import type { ApiTransaction, ApiCategory, ApiBudget, ApiMonthlySummary } from './types';
import type { Transaction, CategoryBudget, MonthlyAnalytics, CategoryBreakdown } from '@/lib/types';
import { TransactionType, BudgetPeriod } from '@/lib/types';

// Category name → display config lookup
const CATEGORY_DISPLAY: Record<string, { icon: string; color: string }> = {
  // Food & Drink (clay)
  'Groceries': { icon: 'shopping_cart', color: '#b0705a' },
  'Dining Out': { icon: 'restaurant', color: '#b0705a' },
  'Fast Food': { icon: 'fastfood', color: '#b0705a' },
  'Coffee/Tea': { icon: 'coffee', color: '#b0705a' },
  'Alcohol/Bars': { icon: 'wine_bar', color: '#b0705a' },

  // Transportation & Travel (steel)
  'Gas/Fuel': { icon: 'local_gas_station', color: '#4f82a0' },
  'Public Transit': { icon: 'directions_bus', color: '#4f82a0' },
  'Rideshare/Taxi': { icon: 'local_taxi', color: '#4f82a0' },
  'Parking': { icon: 'local_parking', color: '#4f82a0' },
  'Vehicle Maintenance': { icon: 'car_repair', color: '#4f82a0' },
  'Travel': { icon: 'flight', color: '#4f82a0' },

  // Housing & Utilities (olive)
  'Rent/Mortgage': { icon: 'home', color: '#94803f' },
  'Utilities': { icon: 'bolt', color: '#94803f' },
  'Internet/Phone': { icon: 'wifi', color: '#94803f' },
  'Insurance': { icon: 'security', color: '#94803f' },
  'Home Goods': { icon: 'chair', color: '#94803f' },
  'Home Office': { icon: 'desk', color: '#94803f' },
  'Education': { icon: 'school', color: '#94803f' },

  // Lifestyle, Shopping & Entertainment (mauve)
  'Entertainment': { icon: 'movie', color: '#8872a8' },
  'Subscriptions': { icon: 'autorenew', color: '#8872a8' },
  'Electronics': { icon: 'devices', color: '#8872a8' },
  'Clothing': { icon: 'checkroom', color: '#8872a8' },
  'Hobbies': { icon: 'palette', color: '#8872a8' },
  'Gifts/Donations': { icon: 'volunteer_activism', color: '#8872a8' },

  // Health & Care (teal)
  'Healthcare': { icon: 'medical_services', color: '#4c8b84' },
  'Personal Care': { icon: 'face', color: '#4c8b84' },
  'Fitness': { icon: 'fitness_center', color: '#4c8b84' },
  'Pet Care': { icon: 'pets', color: '#4c8b84' },

  // Income (green)
  'Salary': { icon: 'payments', color: '#5a8a5c' },
  'Side Hustle Income': { icon: 'monetization_on', color: '#5a8a5c' },
  'Freelance Work': { icon: 'work', color: '#5a8a5c' },
};

const DEFAULT_DISPLAY = { icon: 'category', color: '#80827b' };

function getCategoryDisplay(categoryName: string) {
  return CATEGORY_DISPLAY[categoryName] || DEFAULT_DISPLAY;
}

export function mapTransaction(
  t: ApiTransaction,
  categories: ApiCategory[]
): Transaction {
  const category = categories.find((c) => c.id === t.categoryId);
  const categoryName = category?.name || 'Unknown';
  const display = getCategoryDisplay(categoryName);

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
    description: t.description,
    currency: t.currency,
  };
}

export function mapBudget(
  b: ApiBudget,
  categories: ApiCategory[]
): CategoryBudget {
  const category = categories.find((c) => c.id === b.categoryId);
  const categoryName = b.categoryId ? (category?.name || 'Unknown') : 'All Categories';
  const display = b.categoryId ? getCategoryDisplay(categoryName) : { icon: 'account_balance_wallet', color: '#80827b' };
  const spent = b.currentSpent ?? 0;
  const remaining = b.remainingAmount ?? (b.amount - spent);
  const percentageUsed = b.percentageUsed ?? (b.amount > 0 ? (spent / b.amount) * 100 : 0);

  return {
    id: b.id,
    category: categoryName,
    categoryId: b.categoryId || 'global',
    icon: display.icon,
    color: display.color,
    budgeted: b.amount,
    spent,
    remaining,
    percentageUsed,
    period: b.period as BudgetPeriod,
    warningThreshold: b.warningThreshold,
    isOverBudget: b.isExceeded ?? percentageUsed > 100,
    isNearLimit: b.warningTriggered ?? percentageUsed >= b.warningThreshold,
  };
}

export function mapMonthlySummary(
  s: ApiMonthlySummary,
  categories: ApiCategory[]
): MonthlyAnalytics {
  const totalSpending = s.totalExpense;
  const entries = Object.entries(s.spendingByCategory);

  const categoryBreakdown: CategoryBreakdown[] = entries
    .map(([categoryId, amount]) => {
      const category = categories.find((c) => c.id === categoryId);
      const categoryName = category?.name || 'Unknown';
      const display = getCategoryDisplay(categoryName);
      return {
        category: categoryName,
        categoryId,
        amount,
        percentage: totalSpending > 0 ? (amount / totalSpending) * 100 : 0,
        color: display.color,
        icon: display.icon,
      };
    })
    .sort((a, b) => b.amount - a.amount);

  const topCategories = categoryBreakdown.slice(0, 5);

  return {
    periodStart: s.periodStart,
    periodEnd: s.periodEnd,
    totalSpending: s.totalExpense,
    totalIncome: s.totalIncome,
    netSavings: s.netBalance,
    budgetAdherence: 0, // Not available from backend — would need budget data
    categoryBreakdown,
    topCategories,
    spendingTrend: [], // Not available from monthly summary endpoint
  };
}
