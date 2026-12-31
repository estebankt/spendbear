import { cn } from '@/lib/utils';

interface SegmentedControlProps<T extends string> {
  label: string;
  options: { value: T; label: string }[];
  value: T;
  onChange: (value: T) => void;
}

/** Two to four choices of which one is always active. */
export default function SegmentedControl<T extends string>({ label, options, value, onChange }: SegmentedControlProps<T>) {
  return (
    <div role="group" aria-label={label} className="flex shrink-0 rounded-control border border-control p-0.5">
      {options.map((option) => (
        <button
          key={option.value}
          type="button"
          aria-pressed={option.value === value}
          onClick={() => onChange(option.value)}
          className={cn(
            'h-7 rounded-[3px] px-2.5 text-xs transition-colors',
            option.value === value ? 'bg-accent font-medium text-on-accent' : 'text-muted hover:bg-sunken hover:text-ink'
          )}
        >
          {option.label}
        </button>
      ))}
    </div>
  );
}
