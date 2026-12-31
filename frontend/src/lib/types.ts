/** What the components show. The mappers make these from the API's answers. */

// Transaction Types
export enum TransactionType {
  Income = 'Income',
  Expense = 'Expense',
}

export interface Transaction {
  id: string;
  merchant: string;
  icon: string;
  iconColor: string;
  category: string;
  categoryId: string;
  date: string; // ISO date string
  amount: number;
  type: TransactionType;
  description?: string;
  currency: string;
}

// Budget Types
export enum BudgetPeriod {
  Daily = 'Daily',
  Weekly = 'Weekly',
  Monthly = 'Monthly',
  Yearly = 'Yearly',
}

export interface CategoryBudget {
  id: string;
  name: string;
  category: string;
  categoryId: string;
  icon: string;
  color: string;
  budgeted: number;
  spent: number;
  remaining: number;
  percentageUsed: number;
  period: BudgetPeriod;
  warningThreshold: number; // percentage
  isOverBudget: boolean;
  isNearLimit: boolean; // >= warningThreshold
}

// Analytics Types
export interface CategoryBreakdown {
  category: string;
  categoryId: string;
  amount: number;
  percentage: number;
  color: string;
  icon: string;
}

export interface MonthlyAnalytics {
  periodStart: string; // ISO date
  periodEnd: string; // ISO date
  totalSpending: number;
  totalIncome: number;
  netSavings: number;
  categoryBreakdown: CategoryBreakdown[];
  topCategories: CategoryBreakdown[]; // top 5 by spending
}
