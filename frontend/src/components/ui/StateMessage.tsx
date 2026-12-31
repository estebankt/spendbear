import Icon from './Icon';

interface StateMessageProps {
  kind: 'empty' | 'error';
  title: string;
  description?: string | null;
  /** Buttons below the text */
  action?: React.ReactNode;
}

export default function StateMessage({ kind, title, description, action }: StateMessageProps) {
  return (
    <div role={kind === 'error' ? 'alert' : undefined} className="px-card py-10 text-center">
      {kind === 'error' && <Icon name="error" size={20} className="mb-2 text-danger" />}
      <p className="text-sm font-medium text-ink">{title}</p>
      {description && <p className="mx-auto mt-1 max-w-sm text-sm text-muted">{description}</p>}
      {action && <div className="mt-4 flex justify-center gap-2">{action}</div>}
    </div>
  );
}
