import { CategoryBreakdown } from '@/lib/types';
import { cn, formatCurrency } from '@/lib/utils';
import Icon from '@/components/ui/Icon';
import Meter from '@/components/ui/Meter';

interface CategoryBarsProps {
  categories: CategoryBreakdown[];
  /** When set, each row becomes a toggle button */
  onSelect?: (categoryId: string) => void;
  selectedId?: string | null;
}

/** Share of spending per category, largest first. Shared by the app and the landing page preview. */
export default function CategoryBars({ categories, onSelect, selectedId }: CategoryBarsProps) {
  return (
    <ul className="divide-y">
      {categories.map((cat) => {
        const selected = selectedId === cat.categoryId;
        const content = (
          <>
            <span className="flex items-center gap-2.5 text-[13px]">
              <Icon name={cat.icon} style={{ color: cat.color }} />
              <span className="min-w-0 flex-1 truncate text-left font-medium text-ink">{cat.category}</span>
              <span className="text-right text-ink">{formatCurrency(cat.amount)}</span>
              <span className="w-12 text-right text-muted">{cat.percentage.toFixed(1)}%</span>
            </span>
            {/* Only the bar fades when another row is selected, so the text keeps its contrast */}
            <Meter
              value={cat.percentage}
              className={cn('mt-1.5', !!selectedId && !selected && 'opacity-40')}
            />
          </>
        );

        return (
          <li key={cat.categoryId}>
            {onSelect ? (
              <button
                type="button"
                aria-pressed={selected}
                onClick={() => onSelect(cat.categoryId)}
                className={cn(
                  'block w-full px-card py-2.5 transition-colors -outline-offset-2 hover:bg-sunken',
                  selected && 'bg-sunken'
                )}
              >
                {content}
              </button>
            ) : (
              <div className="px-card py-2.5">{content}</div>
            )}
          </li>
        );
      })}
    </ul>
  );
}
