interface SettingRowProps {
  title: string;
  description?: string;
  /** The control, opposite the text */
  children?: React.ReactNode;
}

/** One setting inside a card. Put several in a `divide-y` list. */
export default function SettingRow({ title, description, children }: SettingRowProps) {
  return (
    <li className="flex items-center justify-between gap-4 px-card py-3 text-sm">
      <div className="min-w-0">
        <p className="font-medium text-ink">{title}</p>
        {description && <p className="break-words text-muted">{description}</p>}
      </div>
      {children}
    </li>
  );
}
