import IconButton from './IconButton';

interface MonthStepperProps {
  label: string;
  onPrev?: () => void;
  onNext?: () => void;
}

export default function MonthStepper({ label, onPrev, onNext }: MonthStepperProps) {
  return (
    <div className="flex h-9 items-center rounded-control border border-control">
      <IconButton icon="chevron_left" label="Previous month" onClick={onPrev} />
      <span aria-live="polite" className="min-w-32 text-center text-sm font-medium text-ink">
        {label}
      </span>
      <IconButton icon="chevron_right" label="Next month" onClick={onNext} disabled={!onNext} />
    </div>
  );
}
