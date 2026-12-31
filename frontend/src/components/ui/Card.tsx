import Link from 'next/link';
import { cn } from '@/lib/utils';

interface CardProps {
  children: React.ReactNode;
  className?: string;
  title?: string;
  description?: string;
  /** Link or button shown opposite the title */
  action?: { label: string } & ({ href: string } | { onClick: () => void });
}

const ACTION = 'shrink-0 text-xs font-medium text-accent hover:underline';

export default function Card({ children, className, title, description, action }: CardProps) {
  return (
    <section className={cn('overflow-hidden rounded-card border bg-surface', className)}>
      {title && (
        <div className="flex items-baseline justify-between gap-4 border-b px-card py-3">
          <div className="flex min-w-0 flex-wrap items-baseline gap-x-3">
            <h2 className="text-sm font-semibold text-ink">{title}</h2>
            {description && <p className="text-xs text-muted">{description}</p>}
          </div>
          {action &&
            ('href' in action ? (
              <Link href={action.href} className={ACTION}>{action.label}</Link>
            ) : (
              <button type="button" onClick={action.onClick} className={ACTION}>{action.label}</button>
            ))}
        </div>
      )}
      {children}
    </section>
  );
}
