import Card from '@/components/ui/Card';
import Icon from '@/components/ui/Icon';
import { mapCategoryAmounts } from '@/lib/api/mappers';
import type { ApiCategory, ApiRangeSummary } from '@/lib/api/types';
import { formatRange } from '@/lib/dates';
import { formatCurrency } from '@/lib/utils';

interface BiggestChangesProps {
  summary: ApiRangeSummary;
  categories: ApiCategory[];
}

const SHOWN = 5;

/** The categories whose spending moved most since the period before. */
export default function BiggestChanges({ summary, categories }: BiggestChangesProps) {
  const now = summary.current.spendingByCategory;
  const before = summary.previous.spendingByCategory;
  const changes = mapCategoryAmounts({ ...before, ...now }, categories)
    .map((category) => ({
      ...category,
      now: now[category.categoryId] ?? 0,
      before: before[category.categoryId] ?? 0,
    }))
    .map((category) => ({ ...category, change: category.now - category.before }))
    .filter(({ change }) => Math.abs(change) >= 0.01)
    .sort((a, b) => Math.abs(b.change) - Math.abs(a.change))
    .slice(0, SHOWN);

  // Without anything to compare with, every category would count as a change
  if (summary.previous.totalExpense === 0 || changes.length === 0) return null;

  return (
    <Card title="Biggest changes" description={`Compared with ${formatRange(summary.previous)}`}>
      <ul className="divide-y">
        {changes.map(({ categoryId, category, icon, color, now, before, change }) => (
          <li key={categoryId} className="flex items-center gap-2.5 px-card py-2.5 text-[13px]">
            <Icon name={icon} style={{ color }} />
            <span className="min-w-0 flex-1">
              <span className="block truncate font-medium text-ink">{category}</span>
              <span className="text-xs text-muted">{formatCurrency(before)} to {formatCurrency(now)}</span>
            </span>
            <span className="flex items-center gap-1 whitespace-nowrap text-ink">
              <Icon name={change > 0 ? 'arrow_upward' : 'arrow_downward'} size={14} className="text-muted" />
              {formatCurrency(Math.abs(change))} {change > 0 ? 'more' : 'less'}
            </span>
          </li>
        ))}
      </ul>
    </Card>
  );
}
