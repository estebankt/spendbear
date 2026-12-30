interface FieldProps {
  label: string;
  hint?: string;
  error?: string;
  children: React.ReactNode;
}

/** Wraps one control, so clicking the label focuses it. Give the control className="field". */
export default function Field({ label, hint, error, children }: FieldProps) {
  return (
    <div>
      <label className="block">
        <span className="mb-1 block text-xs font-medium text-ink">
          {label}
          {hint && <span className="font-normal text-muted"> {hint}</span>}
        </span>
        {children}
      </label>
      {error && <p role="alert" className="mt-1 text-xs text-danger">{error}</p>}
    </div>
  );
}
