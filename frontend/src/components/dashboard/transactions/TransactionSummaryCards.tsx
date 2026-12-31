import StatStrip from '@/components/ui/StatStrip';
import { formatCurrency } from '@/lib/utils';

interface TransactionSummaryCardsProps {
  totalIncome: number;
  totalExpenses: number;
  netBalance: number;
  /** Transactions that the totals leave out */
  otherCurrencies: number;
  loading?: boolean;
}

export default function TransactionSummaryCards({
  totalIncome,
  totalExpenses,
  netBalance,
  otherCurrencies,
  loading,
}: TransactionSummaryCardsProps) {
  return (
    <StatStrip
      className="mb-4"
      loading={loading}
      stats={[
        { label: 'Income', value: formatCurrency(totalIncome), tone: totalIncome > 0 ? 'positive' : 'neutral' },
        { label: 'Spent', value: formatCurrency(totalExpenses) },
        {
          label: 'Net',
          value: formatCurrency(netBalance),
          note: otherCurrencies > 0 ? `Without ${otherCurrencies} in other currencies` : undefined,
          tone: netBalance < 0 ? 'negative' : 'neutral',
        },
      ]}
    />
  );
}
