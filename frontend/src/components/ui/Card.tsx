import Link from 'next/link';
import { cn } from '@/lib/utils';

interface CardProps {
  children: React.ReactNode;
  className?: string;
  title?: string;
  description?: string;
  /** Link shown opposite the title */
  action?: { href: string; label: string };
}

export default function Card({ children, className, title, description, action }: CardProps) {
  return (
    <section className={cn('overflow-hidden rounded-card border bg-surface', className)}>
      {title && (
        <div className="flex items-baseline justify-between gap-4 border-b px-card py-3">
          <div className="flex min-w-0 flex-wrap items-baseline gap-x-3">
            <h2 className="text-sm font-semibold text-ink">{title}</h2>
            {description && <p className="text-xs text-muted">{description}</p>}
          </div>
          {action && (
            <Link href={action.href} className="shrink-0 text-xs font-medium text-accent hover:underline">
              {action.label}
            </Link>
          )}
        </div>
      )}
      {children}
    </section>
  );
}
