import * as m from 'motion/react-m';
import Icon from '@/components/ui/Icon';
import Meter from '@/components/ui/Meter';

interface ImportProgressProps {
  /** Null once the file has arrived */
  uploadedPercent: number | null;
  /** Null until the first answer */
  reading: { transactionsFound: number; percent: number } | null;
}

const STEPS = ['Upload the file', 'Read the transactions', 'Ready to review'];

function readingText(reading: ImportProgressProps['reading']): string {
  if (!reading || reading.transactionsFound === 0) return 'Looking for the first transactions';
  const { transactionsFound: found, percent } = reading;
  const count = `${found} ${found === 1 ? 'transaction' : 'transactions'} found so far`;
  return percent > 0 ? `${count}, about ${percent}% through` : count;
}

/** Shows only what is known: the uploaded part, and how far into the statement the AI is. */
export default function ImportProgress({ uploadedPercent, reading }: ImportProgressProps) {
  const isUploading = uploadedPercent !== null;
  const current = isUploading ? 0 : 1;
  const percent = isUploading ? uploadedPercent : (reading?.percent ?? 0);
  const text = isUploading
    ? uploadedPercent < 100 ? `${uploadedPercent}% uploaded` : 'Uploaded. Checking the file, which can take half a minute'
    : readingText(reading);

  return (
    <div className="p-card">
      <ol className="space-y-4">
        {STEPS.map((step, index) => (
          <li key={step} aria-current={index === current ? 'step' : undefined} className="flex gap-3">
            {index > current ? (
              <span className="h-5 w-5 shrink-0 rounded-full border border-control" />
            ) : (
              <m.span key={index < current ? 'done' : 'current'} initial={{ opacity: 0, scale: 0.5 }} animate={{ opacity: 1, scale: 1 }} className="flex">
                <Icon
                  name={index < current ? 'check' : 'progress_activity'}
                  size={20}
                  className={index < current ? 'text-muted' : 'animate-spin text-accent'}
                />
              </m.span>
            )}
            <div className="min-w-0 flex-1 text-sm">
              <p className={index === current ? 'font-medium text-ink' : 'text-muted'}>{step}</p>
              {index === current && (
                <div role="progressbar" aria-label={step} aria-valuenow={percent} aria-valuetext={text} className="mt-2">
                  <Meter value={percent} />
                  <p className="mt-1.5 text-[13px] text-muted">{text}</p>
                </div>
              )}
            </div>
          </li>
        ))}
      </ol>
      {!isUploading && (
        <p className="mt-5 text-sm text-muted">
          This can take a minute or two. You can close this window. We&apos;ll tell you here in SpendBear when it is ready.
        </p>
      )}
    </div>
  );
}
