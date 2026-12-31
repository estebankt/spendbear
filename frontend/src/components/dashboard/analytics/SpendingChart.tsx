'use client';

import { useState } from 'react';
import Card from '@/components/ui/Card';
import { daysIn, formatCalendarDate, formatRange, todayForInput, type DateRange } from '@/lib/dates';
import { groupingsFor, spendingBars, type Grouping, type SpendingBar } from '@/lib/spending-chart';
import { cn, formatCurrency } from '@/lib/utils';

interface SpendingChartProps {
  range: DateRange;
  daily: { date: string; amount: number }[];
}

const NAMES: Record<Grouping, string> = { day: 'Day', week: 'Week', month: 'Month' };

const barLabel = (bar: SpendingBar) =>
  bar.from === bar.to
    ? formatCalendarDate(bar.from, { weekday: 'short', month: 'short', day: 'numeric' })
    : formatRange(bar);

const compact = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', notation: 'compact', maximumFractionDigits: 1 });

/** A round number just above the highest bar. */
function niceCeiling(value: number): number {
  const step = 10 ** Math.floor(Math.log10(value));
  return [1, 2, 2.5, 5, 10].map((factor) => factor * step).find((ceiling) => ceiling >= value)!;
}

export default function SpendingChart({ range, daily }: SpendingChartProps) {
  const groupings = groupingsFor(range);
  const [chosen, setChosen] = useState<Grouping | null>(null);
  const [activeIndex, setActiveIndex] = useState<number | null>(null);
  const grouping = chosen && groupings.includes(chosen) ? chosen : groupings[0];

  const bars = spendingBars(range, daily, grouping);
  const total = daily.reduce((sum, day) => sum + day.amount, 0);
  const ceiling = niceCeiling(Math.max(...bars.map((bar) => bar.amount), 1));
  const edgeLabel: Intl.DateTimeFormatOptions = {
    month: 'short',
    day: 'numeric',
    ...(range.from.slice(0, 4) !== range.to.slice(0, 4) && { year: 'numeric' }),
  };
  const active = activeIndex === null ? undefined : bars[activeIndex];

  // Days that haven't happened yet would make the average too low
  const today = todayForInput();
  const lastDay = range.to > today && range.from <= today ? today : range.to;
  const averagePerDay = total / daysIn({ from: range.from, to: lastDay });
  const peak = daily.reduce((highest, day) => (day.amount > highest.amount ? day : highest), daily[0]);

  return (
    <Card className="mb-4">
      <div className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 border-b px-card py-2">
        <h2 className="text-sm font-semibold text-ink">Spending over time</h2>
        {groupings.length > 1 && (
          <div role="group" aria-label="Group by" className="flex rounded-control border border-control p-0.5">
            {(['day', 'week', 'month'] as const).filter((option) => groupings.includes(option)).map((option) => (
              <button
                key={option}
                type="button"
                aria-pressed={option === grouping}
                onClick={() => { setChosen(option); setActiveIndex(null); }}
                className={cn(
                  'h-7 rounded-[3px] px-2.5 text-xs transition-colors',
                  option === grouping ? 'bg-accent font-medium text-on-accent' : 'text-muted hover:bg-sunken hover:text-ink'
                )}
              >
                {NAMES[option]}
              </button>
            ))}
          </div>
        )}
      </div>

      <div className="px-card pb-3 pt-3">
        <p className="mb-3 flex min-h-5 flex-wrap gap-x-4 text-[13px] text-muted">
          {active ? (
            <span>
              {barLabel(active)}: <span className="font-medium text-ink">{formatCurrency(active.amount)}</span>
            </span>
          ) : (
            <>
              <span>Average <span className="font-medium text-ink">{formatCurrency(averagePerDay)}</span> a day</span>
              <span>
                Most on {formatCalendarDate(peak.date, { month: 'short', day: 'numeric' })}:{' '}
                <span className="font-medium text-ink">{formatCurrency(peak.amount)}</span>
              </span>
            </>
          )}
        </p>

        <div className="flex gap-2" aria-hidden="true">
          <div className="relative h-44 min-w-0 flex-1" onMouseLeave={() => setActiveIndex(null)}>
            <span className="absolute inset-x-0 top-0 border-t" />
            <span className="absolute inset-x-0 top-1/2 border-t" />
            <span className="absolute inset-x-0 bottom-0 border-t" />
            <div className="absolute inset-0 flex">
              {bars.map((bar, index) => (
                // The whole column reacts, so small bars are easy to hit
                <span
                  key={bar.from}
                  onMouseEnter={() => setActiveIndex(index)}
                  onClick={() => setActiveIndex(index)}
                  className="flex h-full min-w-0 flex-1 items-end justify-center px-px"
                >
                  <span
                    className={cn(
                      'w-full max-w-10 rounded-t-control bg-accent transition-opacity',
                      activeIndex !== null && activeIndex !== index && 'opacity-40'
                    )}
                    style={{ height: `${(bar.amount / ceiling) * 100}%`, minHeight: bar.amount > 0 ? 2 : 0 }}
                  />
                </span>
              ))}
            </div>
          </div>
          <div className="flex h-44 w-10 shrink-0 flex-col justify-between text-right text-xs leading-none text-muted">
            <span>{compact.format(ceiling)}</span>
            <span>{compact.format(ceiling / 2)}</span>
            <span>$0</span>
          </div>
        </div>
        <p aria-hidden="true" className="mr-12 mt-1.5 flex justify-between text-xs text-muted">
          <span>{formatCalendarDate(range.from, edgeLabel)}</span>
          <span>{formatCalendarDate(range.to, edgeLabel)}</span>
        </p>

        <table className="sr-only">
          <caption>Spending by {grouping}</caption>
          <tbody>
            {bars.filter((bar) => bar.amount > 0).map((bar) => (
              <tr key={bar.from}>
                <th scope="row">{barLabel(bar)}</th>
                <td>{formatCurrency(bar.amount)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  );
}
