'use client';

import MonthStepper from '@/components/ui/MonthStepper';
import { cn } from '@/lib/utils';

type Period = 'month' | 'quarter' | 'year';

interface PeriodSelectorProps {
  selectedPeriod: Period;
  onPeriodChange: (period: Period) => void;
  currentPeriodLabel: string;
  onPrev?: () => void;
  onNext?: () => void;
}

const PERIODS: { value: Period; label: string }[] = [
  { value: 'month', label: 'Month' },
  { value: 'quarter', label: 'Quarter' },
  { value: 'year', label: 'Year' },
];

export default function PeriodSelector({
  selectedPeriod,
  onPeriodChange,
  currentPeriodLabel,
  onPrev,
  onNext,
}: PeriodSelectorProps) {
  return (
    <>
      <div role="group" aria-label="Period" className="flex h-9 divide-x overflow-hidden rounded-control border border-control">
        {PERIODS.map(({ value, label }) => (
          <button
            key={value}
            type="button"
            aria-pressed={selectedPeriod === value}
            onClick={() => onPeriodChange(value)}
            className={cn(
              'px-3 text-sm transition-colors -outline-offset-2',
              selectedPeriod === value ? 'bg-sunken font-medium text-ink' : 'text-muted hover:text-ink'
            )}
          >
            {label}
          </button>
        ))}
      </div>
      <MonthStepper label={currentPeriodLabel} onPrev={onPrev} onNext={onNext} />
    </>
  );
}
