import { formatCalendarDate } from '@/lib/dates';
import { cn } from '@/lib/utils';
import type { ApiCategory, ApiParsedTransaction, ParsedTransactionEdit } from '@/lib/api/types';

/** Amounts are kept as text while typing, so "4." doesn't turn into "4". */
export type RowEdit = Omit<ParsedTransactionEdit, 'amount'> & { amount?: string };
export type RowEdits = Record<string, RowEdit>;

export const isIncluded = (row: ApiParsedTransaction, edit?: RowEdit) => edit?.isIncluded ?? row.isIncluded;

export function rowError(row: ApiParsedTransaction, edit?: RowEdit): string | null {
  if (!edit || !isIncluded(row, edit)) return null;
  if (edit.description !== undefined && !edit.description.trim()) return 'Add a description';
  if (edit.amount !== undefined && !Number(edit.amount)) return 'Enter an amount';
  if (edit.date !== undefined && !edit.date) return 'Pick a date';
  return null;
}

interface StatementReviewListProps {
  rows: ApiParsedTransaction[];
  edits: RowEdits;
  categories: ApiCategory[];
  disabled: boolean;
  onEdit: (id: string, change: RowEdit) => void;
}

export default function StatementReviewList({ rows, edits, categories, disabled, onEdit }: StatementReviewListProps) {
  return (
    <ul className="divide-y border-t text-[13px]">
      {rows.map((row) => {
        const edit = edits[row.id];
        const included = isIncluded(row, edit);
        const locked = disabled || !included;
        const amount = edit?.amount ?? row.amount.toFixed(2);
        const error = rowError(row, edit);

        return (
          <li key={row.id} className="px-card py-2.5">
            <div className="grid grid-cols-[auto_1fr_7rem] items-center gap-2 sm:grid-cols-[auto_9rem_1fr_7rem_11rem]">
              <input
                type="checkbox"
                aria-label={`Import ${row.description}`}
                checked={included}
                disabled={disabled}
                onChange={(e) => onEdit(row.id, { isIncluded: e.target.checked })}
                className="size-4 accent-accent"
              />
              <input
                type="date"
                aria-label={`Date of ${row.description}`}
                value={edit?.date ?? row.date.slice(0, 10)}
                disabled={locked}
                onChange={(e) => onEdit(row.id, { date: e.target.value })}
                className="field order-4 col-start-2 sm:order-none sm:col-start-auto"
              />
              <input
                type="text"
                aria-label={`Description of ${row.description}`}
                value={edit?.description ?? row.description}
                maxLength={500}
                disabled={locked}
                onChange={(e) => onEdit(row.id, { description: e.target.value })}
                className="field"
              />
              <input
                type="number"
                step="0.01"
                inputMode="decimal"
                aria-label={`Amount of ${row.description}`}
                value={amount}
                disabled={locked}
                onChange={(e) => onEdit(row.id, { amount: e.target.value })}
                className="field text-right"
              />
              <select
                aria-label={`Category for ${row.description}`}
                value={edit?.newCategoryId ?? row.confirmedCategoryId ?? row.suggestedCategoryId}
                disabled={locked}
                onChange={(e) => onEdit(row.id, { newCategoryId: e.target.value })}
                className="field order-5 sm:order-none"
              >
                {categories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
            </div>
            <Notes row={row} isMoneyIn={Number(amount) < 0} error={error} />
          </li>
        );
      })}
    </ul>
  );
}

function Notes({ row, isMoneyIn, error }: { row: ApiParsedTransaction; isMoneyIn: boolean; error: string | null }) {
  const notes = [
    row.possibleDuplicate &&
      `May already be in your ledger: ${row.possibleDuplicate.description}, ${formatCalendarDate(row.possibleDuplicate.date)}`,
    row.needsCheck && 'Check the amount: it was not found in the statement',
    isMoneyIn && 'Negative: will be added as income',
  ].filter(Boolean);

  return (
    <>
      {notes.map((note, index) => (
        <p key={index} className={cn('mt-1 pl-6 text-xs', isMoneyIn && index === notes.length - 1 ? 'text-muted' : 'text-warning')}>
          {note}
        </p>
      ))}
      {error && <p role="alert" className="mt-1 pl-6 text-xs text-danger">{error}</p>}
    </>
  );
}
