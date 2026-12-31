'use client';

import DateRangePicker from '@/components/ui/DateRangePicker';
import type { DateRange } from '@/lib/dates';
import { TransactionType } from '@/lib/types';
import { useCategories } from '@/lib/hooks/use-categories';

interface TransactionFiltersProps {
  searchQuery: string;
  onSearchChange: (value: string) => void;
  selectedCategory: string;
  onCategoryChange: (value: string) => void;
  selectedType: TransactionType | 'all';
  onTypeChange: (value: TransactionType | 'all') => void;
  range: DateRange | null;
  onRangeChange: (range: DateRange | null) => void;
}

export default function TransactionFilters({
  searchQuery,
  onSearchChange,
  selectedCategory,
  onCategoryChange,
  selectedType,
  onTypeChange,
  range,
  onRangeChange,
}: TransactionFiltersProps) {
  const { data: categories = [] } = useCategories();

  return (
    <div className="mb-4 grid grid-cols-2 gap-2 md:grid-cols-[1fr_auto_12rem_9rem]">
      <input
        type="search"
        aria-label="Search transactions"
        placeholder="Search transactions"
        value={searchQuery}
        onChange={(e) => onSearchChange(e.target.value)}
        className="field col-span-2 md:col-span-1"
      />
      <DateRangePicker className="col-span-2 md:col-span-1" value={range} onChange={onRangeChange} allLabel="All dates" />
      <select
        aria-label="Category"
        value={selectedCategory}
        onChange={(e) => onCategoryChange(e.target.value)}
        className="field"
      >
        <option value="all">All categories</option>
        {categories.map((cat) => (
          <option key={cat.id} value={cat.id}>
            {cat.name}
          </option>
        ))}
      </select>
      <select
        aria-label="Type"
        value={selectedType}
        onChange={(e) => {
          const value = e.target.value;
          onTypeChange(value === 'all' ? 'all' : value as TransactionType);
        }}
        className="field"
      >
        <option value="all">All types</option>
        <option value={TransactionType.Income}>Income</option>
        <option value={TransactionType.Expense}>Expense</option>
      </select>
    </div>
  );
}
