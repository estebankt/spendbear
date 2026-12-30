import { cn } from '@/lib/utils';
import Icon from './Icon';

interface IconButtonProps {
  icon: string;
  label: string;
  onClick?: () => void;
  disabled?: boolean;
  className?: string;
}

export default function IconButton({ icon, label, onClick, disabled, className }: IconButtonProps) {
  return (
    <button
      type="button"
      onClick={onClick}
      disabled={disabled}
      aria-label={label}
      title={label}
      className={cn(
        'inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-control text-muted transition-colors hover:bg-sunken hover:text-ink disabled:cursor-not-allowed disabled:opacity-40',
        className
      )}
    >
      <Icon name={icon} />
    </button>
  );
}
