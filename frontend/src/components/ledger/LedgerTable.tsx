import * as m from 'motion/react-m';
import { Transaction, TransactionType } from '@/lib/types';
import { formatCalendarDate } from '@/lib/dates';
import { cn, formatSigned } from '@/lib/utils';
import Icon from '@/components/ui/Icon';

// Outer cells use the card padding, so columns line up with card titles
const CELL = 'px-cell first:pl-card last:pr-card';
const HEAD = 'h-8 text-xs font-medium text-muted';

interface LedgerTableProps {
  children: React.ReactNode;
  /** Adds a column for row actions */
  actions?: boolean;
}

/** Shared by the app and the landing page preview. */
export function LedgerTable({ children, actions = false }: LedgerTableProps) {
  return (
    <table className="w-full border-collapse text-[13px]">
      <thead className="border-b bg-sunken">
        <tr>
          <th scope="col" className={cn(CELL, HEAD, 'text-left')}>Transaction</th>
          <th scope="col" className={cn(CELL, HEAD, 'hidden text-left md:table-cell')}>Category</th>
          <th scope="col" className={cn(CELL, HEAD, 'hidden text-right md:table-cell')}>Date</th>
          <th scope="col" className={cn(CELL, HEAD, 'text-right')}>Amount</th>
          {actions && <th scope="col" className={cn(CELL, HEAD)}><span className="sr-only">Actions</span></th>}
        </tr>
      </thead>
      <tbody className="divide-y">{children}</tbody>
    </table>
  );
}

interface LedgerRowProps {
  transaction: Transaction;
  showTime?: boolean;
  actions?: React.ReactNode;
  /** Fades in when it is added to a list that is already there */
  animated?: boolean;
}

export function LedgerRow({ transaction, showTime = false, actions, animated = false }: LedgerRowProps) {
  const isIncome = transaction.type === TransactionType.Income;
  const day = { month: 'short', day: '2-digit' } as const;
  const date = formatCalendarDate(transaction.date, day);
  // Imported transactions have no time, which is stored as midnight
  const hasTime = !transaction.date.includes('T00:00:00');
  const dateTime = showTime && hasTime
    ? formatCalendarDate(transaction.date, { ...day, hour: '2-digit', minute: '2-digit' })
    : date;

  return (
    <m.tr
      initial={animated && { opacity: 0 }}
      animate={{ opacity: 1 }}
      exit={{ opacity: 0 }}
      className="h-row transition-colors hover:bg-sunken"
    >
      <td className={cn(CELL, 'w-full max-w-0 py-1.5')}>
        <div className="flex items-center gap-2.5">
          <Icon name={transaction.icon} style={{ color: transaction.iconColor }} />
          <div className="min-w-0">
            <p className="truncate font-medium text-ink">{transaction.merchant}</p>
            {transaction.notes && (
              <p className="truncate text-xs text-muted" title={transaction.notes}>{transaction.notes}</p>
            )}
            <p className="truncate text-xs text-muted md:hidden">
              {date} · {transaction.category}
            </p>
          </div>
        </div>
      </td>
      <td className={cn(CELL, 'hidden whitespace-nowrap text-muted md:table-cell')}>{transaction.category}</td>
      <td className={cn(CELL, 'hidden whitespace-nowrap text-right text-muted md:table-cell')}>{dateTime}</td>
      <td className={cn(CELL, 'whitespace-nowrap text-right font-medium', isIncome ? 'text-positive' : 'text-negative')}>
        {formatSigned(transaction.amount, isIncome, transaction.currency)}
      </td>
      {actions && <td className="whitespace-nowrap pr-2 text-right">{actions}</td>}
    </m.tr>
  );
}
