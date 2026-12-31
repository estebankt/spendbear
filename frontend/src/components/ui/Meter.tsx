import * as m from 'motion/react-m';
import { cn } from '@/lib/utils';

interface MeterProps {
  /** 0 to 100. Larger values fill the track. */
  value: number;
  tone?: 'accent' | 'positive' | 'warning' | 'negative';
  className?: string;
}

const TONES = {
  accent: 'bg-accent',
  positive: 'bg-positive',
  warning: 'bg-warning',
  negative: 'bg-negative',
};

/** The value must also be written out next to the bar. */
export default function Meter({ value, tone = 'accent', className }: MeterProps) {
  const width = Math.min(100, Math.max(0, value));
  return (
    <span aria-hidden="true" className={cn('block h-1.5 overflow-hidden rounded-full bg-sunken', className)}>
      {/* Slides in from the left, which keeps its end round */}
      <m.span
        initial={{ x: '-100%' }}
        animate={{ x: `${width - 100}%` }}
        className={cn('block h-full rounded-full', TONES[tone])}
      />
    </span>
  );
}
