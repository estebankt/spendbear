import { cn } from '@/lib/utils';
import Icon from './Icon';

export default function Logo({ className }: { className?: string }) {
  return (
    <span className={cn('inline-flex items-center gap-2', className)}>
      <span className="flex h-7 w-7 items-center justify-center rounded-control bg-ink text-canvas">
        <Icon name="pets" size={18} />
      </span>
      <span className="text-base font-semibold tracking-tight text-ink">SpendBear</span>
    </span>
  );
}
