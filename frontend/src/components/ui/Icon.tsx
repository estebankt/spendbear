import { cn } from '@/lib/utils';

interface IconProps {
  name: string;
  size?: number;
  className?: string;
  style?: React.CSSProperties;
}

/** Decorative only. Put the meaning in nearby text or an aria-label on the control. */
export default function Icon({ name, size = 18, className, style }: IconProps) {
  return (
    <span aria-hidden="true" className={cn('icon', className)} style={{ fontSize: size, ...style }}>
      {name}
    </span>
  );
}
