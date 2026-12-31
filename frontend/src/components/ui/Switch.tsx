import { cn } from '@/lib/utils';

interface SwitchProps {
  label: string;
  checked: boolean;
  onChange: (checked: boolean) => void;
}

/** For a setting that applies right away. */
export default function Switch({ label, checked, onChange }: SwitchProps) {
  return (
    <button
      type="button"
      role="switch"
      aria-checked={checked}
      aria-label={label}
      onClick={() => onChange(!checked)}
      className={cn(
        'flex h-6 w-10 shrink-0 items-center rounded-full border p-0.5 transition-colors',
        checked ? 'border-accent bg-accent' : 'border-control bg-surface'
      )}
    >
      <span className={cn('h-[18px] w-[18px] rounded-full transition-transform', checked ? 'translate-x-4 bg-on-accent' : 'bg-control')} />
    </button>
  );
}
