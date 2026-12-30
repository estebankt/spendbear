import StatStrip from '@/components/ui/StatStrip';
import { formatCurrency } from '@/lib/utils';

interface TransactionSummaryCardsProps {
  totalIncome: number;
  totalExpenses: number;
  netBalance: number;
  loading?: boolean;
}

export default function TransactionSummaryCards({
  totalIncome,
  totalExpenses,
  netBalance,
  loading,
}: TransactionSummaryCardsProps) {
  return (
    <StatStrip
      className="mb-4"
      loading={loading}
      stats={[
        { label: 'Income shown', value: formatCurrency(totalIncome), tone: totalIncome > 0 ? 'positive' : 'neutral' },
        { label: 'Spent shown', value: formatCurrency(totalExpenses) },
        { label: 'Net shown', value: formatCurrency(netBalance), tone: netBalance < 0 ? 'negative' : 'neutral' },
      ]}
    />
  );
}
