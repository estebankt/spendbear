import BudgetLine from '@/components/ledger/BudgetLine';
import StatStrip from '@/components/ui/StatStrip';
import { TransactionType } from '@/lib/types';
import { formatCurrency } from '@/lib/utils';
import { latestMonth, sampleBudgets } from './sample-data';

function ImportExample() {
  const rows = latestMonth.transactions.filter((t) => t.type === TransactionType.Expense).slice(0, 4);

  return (
    <div className="overflow-hidden rounded-card border bg-surface text-[13px]">
      <p className="border-b px-card py-3 text-muted">
        Found {rows.length} transactions in <span className="text-ink">statement.pdf</span>
      </p>
      <ul className="divide-y">
        {rows.map((row) => (
          <li key={row.id} className="flex items-center gap-4 px-card py-2">
            <span className="min-w-0 flex-1 truncate font-medium text-ink">{row.merchant}</span>
            <span className="rounded-control border border-control px-2 py-1 text-xs text-ink">{row.category}</span>
            <span className="w-16 text-right font-medium text-ink">{formatCurrency(row.amount)}</span>
          </li>
        ))}
      </ul>
    </div>
  );
}

function BudgetExample() {
  return (
    <div className="divide-y rounded-card border bg-surface">
      {sampleBudgets.map((budget) => (
        <BudgetLine key={budget.id} budget={budget} />
      ))}
    </div>
  );
}

function MonthExample() {
  const { totalIncome, totalSpending, netSavings } = latestMonth.summary;

  return (
    <StatStrip
      stats={[
        { label: 'Income', value: formatCurrency(totalIncome), tone: 'positive' },
        {
          label: 'Spent',
          value: formatCurrency(totalSpending),
          note: `${Math.round((totalSpending / totalIncome) * 100)}% of income`,
        },
        { label: 'Net', value: formatCurrency(netSavings) },
        { label: 'Savings rate', value: `${Math.round((netSavings / totalIncome) * 100)}%` },
      ]}
    />
  );
}

const FEATURES = [
  {
    index: '2.1',
    title: 'Import a statement',
    description: 'Drop in a PDF from your bank. SpendBear lists the purchases it finds and suggests a category for each.',
    facts: ['Change any category before you import', 'Nothing joins your ledger until you confirm', 'Or add transactions by hand'],
    example: <ImportExample />,
  },
  {
    index: '2.2',
    title: 'Set a limit',
    description: 'Give a category a budget, or set one for everything. You choose how close is too close.',
    facts: ['Weekly, monthly or custom periods', 'A warning at the percentage you pick', 'Another when you go over'],
    example: <BudgetExample />,
  },
  {
    index: '2.3',
    title: 'Read the month',
    description: 'What came in, what went out, and what was left. Step back through earlier months to compare.',
    facts: ['Income, spending and net at the top', 'Every category ranked by amount', 'Your savings rate, worked out for you'],
    example: <MonthExample />,
  },
];

export default function FeaturesSection() {
  return (
    <div className="border-b">
      {FEATURES.map(({ index, title, description, facts, example }) => (
        <article key={index} className="grid gap-x-8 gap-y-6 border-t py-8 lg:grid-cols-12 lg:py-12">
          <p className="font-mono text-sm text-accent lg:col-span-1 lg:pt-1.5">{index}</p>
          <div className="lg:col-span-5">
            <h3 className="text-2xl font-semibold tracking-tight text-ink">{title}</h3>
            <p className="mt-3 max-w-md text-pretty text-[17px] leading-relaxed text-muted">{description}</p>
            <ul className="mt-6 max-w-md divide-y border-y text-sm text-ink">
              {facts.map((fact) => (
                <li key={fact} className="py-2.5">{fact}</li>
              ))}
            </ul>
          </div>
          <div data-density="compact" className="min-w-0 lg:col-span-6">
            {example}
            <p className="mt-2 text-xs text-muted">Sample data</p>
          </div>
        </article>
      ))}
    </div>
  );
}
