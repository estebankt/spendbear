import { CategoryBudget } from '@/lib/types';
import { cn, formatCurrency } from '@/lib/utils';
import Icon from '@/components/ui/Icon';
import Meter from '@/components/ui/Meter';

type BudgetLineProps = {
  budget: Pick<
    CategoryBudget,
    'name' | 'category' | 'period' | 'icon' | 'color' | 'spent' | 'budgeted' | 'remaining' | 'percentageUsed' | 'isOverBudget' | 'isNearLimit' | 'isPaused'
  >;
  /** The days it covers */
  dates?: string;
  actions?: React.ReactNode;
};

/** One budget: what was spent, the limit, and how close it is. Shared by the app and the landing page. */
export default function BudgetLine({ budget, dates, actions }: BudgetLineProps) {
  const { name, category, period, icon, color, spent, budgeted, remaining, percentageUsed, isOverBudget, isNearLimit, isPaused } = budget;
  const tone = isPaused ? 'muted' : isOverBudget ? 'negative' : isNearLimit ? 'warning' : 'positive';
  const text = { negative: 'text-negative', warning: 'text-warning', positive: 'text-muted', muted: 'text-muted' }[tone];

  return (
    <div className="px-card py-2.5">
      <div className={cn('flex items-center gap-x-2.5 text-[13px]', !!actions && 'max-sm:flex-wrap')}>
        <Icon name={icon} style={{ color }} />
        <span className="min-w-0 flex-1 truncate">
          <span className="font-medium text-ink">{name}</span>
          <span className="ml-2 text-xs text-muted">
            {name === category ? period : `${category}, ${period.toLowerCase()}`}
          </span>
        </span>
        <span className={cn('whitespace-nowrap text-right text-muted', !!actions && 'max-sm:order-last max-sm:w-full max-sm:pl-7 max-sm:text-left')}>
          <span className="font-medium text-ink">{formatCurrency(spent)}</span> of {formatCurrency(budgeted)}
        </span>
        {actions}
      </div>
      <Meter value={percentageUsed} tone={tone} className="mt-1.5" />
      <p className={cn('mt-1 flex justify-between gap-4 text-xs', text)}>
        <span className={cn((tone === 'negative' || tone === 'warning') && 'font-medium')}>
          {isPaused && 'Paused, '}
          {isOverBudget
            ? `${isPaused ? 'over' : 'Over'} by ${formatCurrency(Math.abs(remaining))}`
            : `${isNearLimit && !isPaused ? 'Near limit, ' : ''}${formatCurrency(remaining)} left`}
        </span>
        <span className="whitespace-nowrap">
          {dates && <span className="mr-3 text-muted">{dates}</span>}
          {Math.floor(percentageUsed)}%
        </span>
      </p>
    </div>
  );
}
