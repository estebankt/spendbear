'use client';

import { TransactionType } from '@/lib/types';
import { useCategories } from '@/lib/hooks/use-categories';

interface TransactionFiltersProps {
  searchQuery: string;
  onSearchChange: (value: string) => void;
  selectedCategory: string;
  onCategoryChange: (value: string) => void;
  selectedType: TransactionType | 'all';
  onTypeChange: (value: TransactionType | 'all') => void;
}

export default function TransactionFilters({
  searchQuery,
  onSearchChange,
  selectedCategory,
  onCategoryChange,
  selectedType,
  onTypeChange,
}: TransactionFiltersProps) {
  const { data: categories = [] } = useCategories();

  return (
    <div className="mb-4 grid grid-cols-2 gap-2 md:grid-cols-[1fr_12rem_10rem]">
      <input
        type="search"
        aria-label="Search transactions"
        placeholder="Search transactions"
        value={searchQuery}
        onChange={(e) => onSearchChange(e.target.value)}
        className="field col-span-2 md:col-span-1"
      />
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
