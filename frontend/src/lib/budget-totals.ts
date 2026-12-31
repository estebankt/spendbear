import { BudgetPeriod, type CategoryBudget } from './types';

export interface PeriodTotal {
  period: BudgetPeriod;
  budgeted: number;
  spent: number;
}

const tightest = (budgets: CategoryBudget[]) =>
  budgets.reduce((a, b) => (b.remaining < a.remaining ? b : a));

/**
 * One total per period, because a yearly and a monthly limit can't be added up. A budget for all
 * categories already contains the category budgets, so it stands alone. The same goes for two
 * budgets of one category: only the one with the least left counts. Paused budgets don't count.
 */
export function totalsByPeriod(budgets: CategoryBudget[]): PeriodTotal[] {
  return Object.values(BudgetPeriod).flatMap((period) => {
    const inPeriod = budgets.filter((budget) => budget.period === period && !budget.isPaused);
    if (inPeriod.length === 0) return [];

    const overall = inPeriod.filter((budget) => budget.categoryId === 'global');
    const counted =
      overall.length > 0
        ? [tightest(overall)]
        : [...new Set(inPeriod.map((budget) => budget.categoryId))].map((categoryId) =>
            tightest(inPeriod.filter((budget) => budget.categoryId === categoryId))
          );

    return [{
      period,
      budgeted: counted.reduce((sum, budget) => sum + budget.budgeted, 0),
      spent: counted.reduce((sum, budget) => sum + budget.spent, 0),
    }];
  });
}
