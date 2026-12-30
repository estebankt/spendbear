import { cn } from '@/lib/utils';
import Skeleton from './Skeleton';

export interface Stat {
  label: string;
  value: string;
  note?: string;
  tone?: 'positive' | 'negative' | 'neutral';
}

interface StatStripProps {
  stats: Stat[];
  loading?: boolean;
  className?: string;
}

const TONES = {
  positive: 'text-positive',
  negative: 'text-negative',
  neutral: 'text-ink',
};

/** One row of figures. Stacks into label/value lines when its container is narrow. */
export default function StatStrip({ stats, loading, className }: StatStripProps) {
  return (
    <div className={cn('@container', className)}>
      <dl className="flex flex-col divide-y rounded-card border bg-surface @2xl:flex-row @2xl:divide-x @2xl:divide-y-0">
        {stats.map((stat) => (
          <div
            key={stat.label}
            className="flex flex-1 items-center justify-between gap-4 px-card py-2.5 @2xl:block @2xl:py-3"
          >
            <dt className="text-xs font-medium text-muted">{stat.label}</dt>
            <dd className="text-right @2xl:mt-1 @2xl:text-left">
              {loading ? (
                <Skeleton className="h-7 w-24" />
              ) : (
                <>
                  <span className={cn('block text-lg font-semibold tracking-tight @2xl:text-[22px] @2xl:leading-7', TONES[stat.tone ?? 'neutral'])}>
                    {stat.value}
                  </span>
                  {stat.note && <span className="block text-xs text-muted">{stat.note}</span>}
                </>
              )}
            </dd>
          </div>
        ))}
      </dl>
    </div>
  );
}
