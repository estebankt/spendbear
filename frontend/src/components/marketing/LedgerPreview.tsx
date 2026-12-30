'use client';

import { useState } from 'react';
import CategoryBars from '@/components/ledger/CategoryBars';
import { LedgerRow, LedgerTable } from '@/components/ledger/LedgerTable';
import StatStrip, { type Stat } from '@/components/ui/StatStrip';
import { cn, formatCurrency } from '@/lib/utils';
import { sampleMonths } from './sample-data';

/** Working preview of the ledger and monthly breakdown, on sample data. */
export default function LedgerPreview() {
  const [monthIndex, setMonthIndex] = useState(sampleMonths.length - 1);
  const [categoryId, setCategoryId] = useState<string | null>(null);

  const { name, transactions, summary } = sampleMonths[monthIndex];
  const previous = sampleMonths[monthIndex - 1];
  const selected = summary.categoryBreakdown.find((c) => c.categoryId === categoryId);
  const rows = selected ? transactions.filter((t) => t.categoryId === selected.categoryId) : transactions;
  const largest = summary.categoryBreakdown[0];

  const selectMonth = (index: number) => {
    setMonthIndex(index);
    // A category may have no spending in the new month
    const stillThere = sampleMonths[index].summary.categoryBreakdown.some((c) => c.categoryId === categoryId);
    if (!stillThere) setCategoryId(null);
  };

  const compareWithPrevious = () => {
    if (!previous) return '';
    const before = selected
      ? previous.summary.categoryBreakdown.find((c) => c.categoryId === selected.categoryId)?.amount ?? 0
      : previous.summary.totalSpending;
    const difference = (selected ? selected.amount : summary.totalSpending) - before;
    if (Math.abs(difference) < 0.005) return ` That is the same as ${previous.name}.`;
    return ` That is ${formatCurrency(Math.abs(difference))} ${difference > 0 ? 'more' : 'less'} than ${previous.name}.`;
  };

  const sentence = selected
    ? `You spent ${formatCurrency(selected.amount)} on ${selected.category} in ${name}.${compareWithPrevious()}`
    : `You spent ${formatCurrency(summary.totalSpending)} in ${name}.${compareWithPrevious()} The largest share was ${largest.category}, at ${Math.round(largest.percentage)}%.`;

  const stats: Stat[] = selected
    ? [
        { label: `${selected.category} in ${name}`, value: formatCurrency(selected.amount) },
        { label: 'Share of spending', value: `${selected.percentage.toFixed(1)}%` },
        { label: 'Transactions', value: String(rows.length) },
      ]
    : [
        { label: 'Income', value: formatCurrency(summary.totalIncome), tone: 'positive' },
        { label: 'Spent', value: formatCurrency(summary.totalSpending) },
        { label: 'Net', value: formatCurrency(summary.netSavings), tone: summary.netSavings < 0 ? 'negative' : 'neutral' },
      ];

  return (
    <div data-density="compact">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <div role="group" aria-label="Month" className="flex h-9 divide-x overflow-hidden rounded-control border border-control">
          {sampleMonths.map((month, index) => (
            <button
              key={month.name}
              type="button"
              aria-pressed={index === monthIndex}
              onClick={() => selectMonth(index)}
              className={cn(
                'px-3 text-sm transition-colors -outline-offset-2',
                index === monthIndex ? 'bg-sunken font-medium text-ink' : 'text-muted hover:text-ink'
              )}
            >
              {month.name}
            </button>
          ))}
        </div>
        <p className="text-xs text-muted">Sample data</p>
      </div>

      <StatStrip stats={stats} />

      <div className="mt-4 grid items-start gap-4 lg:grid-cols-[3fr_2fr]">
        {/* Fixed height from lg up, so filtering does not move the page */}
        <div className="overflow-hidden rounded-card border bg-surface lg:h-[27.125rem]">
          <LedgerTable>
            {rows.map((transaction) => (
              <LedgerRow key={transaction.id} transaction={transaction} />
            ))}
          </LedgerTable>
        </div>

        <div>
          <div className="overflow-hidden rounded-card border bg-surface">
            <div className="flex h-10 items-center justify-between border-b px-card">
              <h3 className="text-sm font-semibold text-ink">Spending by category</h3>
              {selected ? (
                <button
                  type="button"
                  onClick={() => setCategoryId(null)}
                  className="text-xs font-medium text-accent hover:underline"
                >
                  Show all
                </button>
              ) : (
                <span className="text-xs text-muted">Pick one to filter</span>
              )}
            </div>
            <CategoryBars
              categories={summary.categoryBreakdown}
              selectedId={selected?.categoryId ?? null}
              onSelect={(id) => setCategoryId(id === categoryId ? null : id)}
            />
          </div>
        </div>
      </div>

      <p aria-live="polite" className="mt-6 max-w-2xl text-pretty text-lg text-ink">
        {sentence}
      </p>
    </div>
  );
}
