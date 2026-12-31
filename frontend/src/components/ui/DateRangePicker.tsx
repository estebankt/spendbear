'use client';

import { AnimatePresence } from 'motion/react';
import * as m from 'motion/react-m';
import { useCallback, useRef, useState } from 'react';
import { DayPicker } from 'react-day-picker';
import { formatRange, rangePresets, type DateRange } from '@/lib/dates';
import { useDismiss } from '@/lib/hooks/use-dismiss';
import { cn } from '@/lib/utils';
import Button from './Button';
import Icon from './Icon';

interface DateRangePickerProps {
  /** Null means no limit */
  value: DateRange | null;
  onChange: (range: DateRange | null) => void;
  /** Adds a choice without a limit, with this name */
  allLabel?: string;
  className?: string;
}

// The calendar works with the browser's own dates
const toLocal = (date: string) => new Date(`${date}T00:00:00`);
const fromLocal = (date: Date) =>
  [date.getFullYear(), date.getMonth() + 1, date.getDate()].map((part) => String(part).padStart(2, '0')).join('-');

const NAV = 'inline-flex h-8 w-8 items-center justify-center rounded-control text-muted transition-colors hover:bg-sunken hover:text-ink';

const CLASSES = {
  root: 'relative mx-auto w-fit',
  month_caption: 'flex h-8 items-center justify-center text-sm font-medium text-ink',
  nav: 'absolute inset-x-0 top-0 flex justify-between',
  button_previous: NAV,
  button_next: NAV,
  month_grid: 'mt-2 border-collapse',
  weekday: 'h-8 w-9 text-xs font-normal text-muted',
  day: 'p-0 text-center text-[13px]',
  day_button: 'h-9 w-9 rounded-control text-ink transition-colors hover:bg-sunken',
  today: 'font-semibold underline underline-offset-4',
  outside: 'opacity-40',
  range_start: 'rounded-l-control bg-sunken [&>button]:bg-accent [&>button]:text-on-accent',
  range_end: 'rounded-r-control bg-sunken [&>button]:bg-accent [&>button]:text-on-accent',
  range_middle: 'bg-sunken',
};

/** Common ranges, a calendar, and two fields to type the days in. */
export default function DateRangePicker({ value, onChange, allLabel, className }: DateRangePickerProps) {
  const [isOpen, setIsOpen] = useState(false);
  const ref = useRef<HTMLDivElement>(null);
  const close = useCallback(() => setIsOpen(false), []);
  useDismiss(ref, isOpen, close);

  const preset = rangePresets().find(({ from, to }) => from === value?.from && to === value?.to);
  const choose = (range: DateRange | null) => {
    onChange(range);
    close();
  };

  return (
    <div ref={ref} className={cn('relative', className)}>
      <button
        type="button"
        aria-expanded={isOpen}
        aria-haspopup="dialog"
        onClick={() => setIsOpen(!isOpen)}
        className="flex h-11 w-full items-center gap-2 whitespace-nowrap rounded-control border border-control bg-surface px-2.5 text-sm text-ink transition-colors hover:bg-sunken md:h-9"
      >
        <Icon name="calendar_month" className="text-muted" />
        <span className="sr-only">Dates:</span>
        {preset?.label ?? (value ? formatRange(value) : allLabel)}
      </button>
      <AnimatePresence>
        {isOpen && <Panel value={value} onChoose={choose} allLabel={allLabel} activeLabel={value ? preset?.label : allLabel} />}
      </AnimatePresence>
    </div>
  );
}

interface PanelProps {
  value: DateRange | null;
  onChoose: (range: DateRange | null) => void;
  allLabel?: string;
  activeLabel?: string;
}

function Panel({ value, onChoose, allLabel, activeLabel }: PanelProps) {
  const [from, setFrom] = useState(value?.from ?? '');
  const [to, setTo] = useState(value?.to ?? '');
  const isValid = !!from && !!to && from <= to;

  const choices = [...(allLabel ? [{ label: allLabel, range: null }] : []), ...rangePresets().map((range) => ({ label: range.label, range }))];

  return (
    <m.div
      initial={{ opacity: 0, y: -4 }}
      animate={{ opacity: 1, y: 0 }}
      exit={{ opacity: 0, y: -4 }}
      role="dialog"
      aria-label="Choose dates"
      className="fixed inset-x-4 top-16 z-40 max-h-[calc(100dvh-9rem)] overflow-auto rounded-card border border-control bg-surface md:absolute md:inset-x-auto md:right-0 md:top-full md:mt-1 md:flex md:max-h-none"
    >
      <ul className="flex flex-wrap gap-1 border-b p-2 md:w-36 md:flex-col md:border-b-0 md:border-r">
        {choices.map(({ label, range }) => (
          <li key={label}>
            <button
              type="button"
              aria-pressed={label === activeLabel}
              onClick={() => onChoose(range && { from: range.from, to: range.to })}
              className={cn(
                'h-9 w-full whitespace-nowrap rounded-control px-2.5 text-left text-sm transition-colors hover:bg-sunken',
                label === activeLabel ? 'bg-sunken font-medium text-ink' : 'text-muted'
              )}
            >
              {label}
            </button>
          </li>
        ))}
      </ul>
      <form
        className="space-y-3 p-3"
        onSubmit={(event) => {
          event.preventDefault();
          if (isValid) onChoose({ from, to });
        }}
      >
        <DayPicker
          mode="range"
          resetOnSelect
          showOutsideDays
          defaultMonth={toLocal(to || fromLocal(new Date()))}
          selected={{ from: from ? toLocal(from) : undefined, to: to ? toLocal(to) : undefined }}
          onSelect={(range) => {
            setFrom(range?.from ? fromLocal(range.from) : '');
            setTo(range?.to ? fromLocal(range.to) : '');
          }}
          classNames={CLASSES}
          components={{
            Chevron: ({ orientation }) => <Icon name={orientation === 'left' ? 'chevron_left' : 'chevron_right'} />,
          }}
        />
        <div className="grid grid-cols-2 gap-2">
          <label className="text-xs font-medium text-ink">
            From
            <input type="date" value={from} max={to || undefined} onChange={(event) => setFrom(event.target.value)} className="field mt-1 min-w-0" />
          </label>
          <label className="text-xs font-medium text-ink">
            To
            <input type="date" value={to} min={from || undefined} onChange={(event) => setTo(event.target.value)} className="field mt-1 min-w-0" />
          </label>
        </div>
        <div className="flex justify-end">
          <Button type="submit" size="sm" disabled={!isValid}>
            Show these dates
          </Button>
        </div>
      </form>
    </m.div>
  );
}
