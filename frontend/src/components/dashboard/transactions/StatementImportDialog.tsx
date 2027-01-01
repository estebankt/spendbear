'use client';

import { useState } from 'react';
import { useDropzone } from 'react-dropzone';
import { useCategories } from '@/lib/hooks/use-categories';
import {
  useCancelImport,
  useConfirmImport,
  useRetryImport,
  useStatementImport,
  useStatementImports,
  useUploadStatement,
} from '@/lib/hooks/use-statement-import';
import Button from '@/components/ui/Button';
import Dialog from '@/components/ui/Dialog';
import Icon from '@/components/ui/Icon';
import StateMessage from '@/components/ui/StateMessage';
import ImportProgress from './ImportProgress';
import StatementReviewList, { isIncluded, rowError, type RowEdit, type RowEdits } from './StatementReviewList';
import { cn, formatDate } from '@/lib/utils';
import type { ApiStatementUploadSummary } from '@/lib/api/types';

// Vercel refuses larger requests before they reach our code
const MAX_FILE_MB = 4;

interface StatementImportDialogProps {
  /** An import to go on with. Without it, the customer chooses a file */
  initialId: string | null;
  onClose: () => void;
}

const plural = (count: number) => `${count} ${count === 1 ? 'transaction' : 'transactions'}`;

/** Mount it only while open, so each time starts fresh. Unfinished imports are offered again. */
export default function StatementImportDialog({ initialId, onClose }: StatementImportDialogProps) {
  const [uploadId, setUploadId] = useState(initialId);
  const [uploadedPercent, setUploadedPercent] = useState(0);
  const [edits, setEdits] = useState<RowEdits>({});
  const [importedCount, setImportedCount] = useState<number | null>(null);

  const { data: categories = [] } = useCategories();
  const { data: upload, isError: loadFailed } = useStatementImport(uploadId);
  const uploadMutation = useUploadStatement();
  const retryMutation = useRetryImport();
  const confirmMutation = useConfirmImport();
  const cancelMutation = useCancelImport();

  const isBusy = uploadMutation.isPending || confirmMutation.isPending || cancelMutation.isPending;

  const editRow = (id: string, change: RowEdit) =>
    setEdits((previous) => ({ ...previous, [id]: { ...previous[id], ...change } }));

  const discard = () => {
    if (uploadId) cancelMutation.mutate(uploadId, { onSuccess: onClose });
  };

  if (importedCount !== null) {
    return (
      <ImportFrame title="Import complete" onClose={onClose} footer={<Button size="sm" onClick={onClose}>Done</Button>}>
        <StateMessage kind="empty" title={`${plural(importedCount)} imported`} description="They are in your ledger now." />
      </ImportFrame>
    );
  }

  if (!uploadId && !uploadMutation.isPending) {
    return (
      <ImportFrame
        title="Import a statement"
        onClose={onClose}
        footer={<Button variant="secondary" size="sm" onClick={onClose}>Close</Button>}
      >
        <ChooseFile
          onFile={(file) => {
            setUploadedPercent(0);
            uploadMutation.mutate({ file, onProgress: setUploadedPercent }, { onSuccess: ({ id }) => setUploadId(id) });
          }}
        />
        <UnfinishedImports onOpen={setUploadId} />
      </ImportFrame>
    );
  }

  if (loadFailed && !upload) {
    return (
      <ImportFrame title="Import a statement" onClose={onClose} footer={<Button size="sm" onClick={onClose}>Close</Button>}>
        <StateMessage kind="error" title="The import could not be loaded" description="Open it again from the import window." />
      </ImportFrame>
    );
  }

  if (upload?.status === 'Failed') {
    return (
      <ImportFrame
        title="The statement could not be read"
        onClose={onClose}
        footer={
          <>
            <Button variant="secondary" size="sm" onClick={() => setUploadId(null)}>Choose another file</Button>
            {upload.canRetry && (
              <Button size="sm" onClick={() => retryMutation.mutate(upload.id)} disabled={retryMutation.isPending}>
                {retryMutation.isPending ? 'Starting...' : 'Try again'}
              </Button>
            )}
          </>
        }
      >
        <StateMessage kind="error" title={upload.originalFileName} description={upload.errorMessage} />
      </ImportFrame>
    );
  }

  if (upload?.status !== 'PendingReview') {
    return (
      <ImportFrame
        title="Reading your statement"
        onClose={onClose}
        busy={uploadMutation.isPending || cancelMutation.isPending}
        footer={
          <>
            <Button variant="secondary" size="sm" onClick={discard} disabled={!uploadId || cancelMutation.isPending}>
              Cancel import
            </Button>
            <Button size="sm" onClick={onClose} disabled={!uploadId}>Close and continue later</Button>
          </>
        }
      >
        <ImportProgress uploadedPercent={uploadId ? null : uploadedPercent} reading={upload?.progress ?? null} />
      </ImportFrame>
    );
  }

  const rows = upload.parsedTransactions;
  const included = rows.filter((row) => isIncluded(row, edits[row.id]));
  const hasErrors = rows.some((row) => rowError(row, edits[row.id]));
  const uncheckedDuplicates = rows.filter((row) => row.possibleDuplicate && !row.isIncluded).length;

  const confirm = () => {
    const updates = Object.entries(edits).map(([parsedTransactionId, { amount, date, ...edit }]) => {
      const row = rows.find((candidate) => candidate.id === parsedTransactionId)!;
      // An unticked row can be left half edited. Only the tick matters then.
      if (!isIncluded(row, edits[parsedTransactionId])) return { parsedTransactionId, isIncluded: false };
      return {
        parsedTransactionId,
        ...edit,
        amount: amount === undefined ? undefined : Number(amount),
        date: date === undefined ? undefined : `${date}T00:00:00Z`,
      };
    });
    confirmMutation.mutate({ id: upload.id, updates }, { onSuccess: () => setImportedCount(included.length) });
  };

  return (
    <ImportFrame
      title="Review transactions"
      onClose={onClose}
      busy={isBusy}
      footer={
        <>
          <Button variant="secondary" size="sm" onClick={discard} disabled={isBusy}>Discard</Button>
          <Button size="sm" onClick={confirm} disabled={isBusy || hasErrors || included.length === 0}>
            {confirmMutation.isPending ? 'Importing...' : `Import ${plural(included.length)}`}
          </Button>
        </>
      }
    >
      <div className="space-y-1 break-words px-card py-3 text-sm text-muted">
        <p>
          Found {plural(rows.length)} in <span className="text-ink">{upload.originalFileName}</span>. Correct
          what is wrong and untick what you don&apos;t want.
        </p>
        <p>
          Fees, taxes and interest are included. Some statements list them twice, so check for repeats.
          Payments and refunds are usually left out. Add any you want to track by hand.
        </p>
        {uncheckedDuplicates > 0 && (
          <p className="text-warning">
            {uncheckedDuplicates} {uncheckedDuplicates === 1 ? 'is' : 'are'} unticked because the same
            transaction is already in your ledger.
          </p>
        )}
        {upload.leftOutRows > 0 && (
          <p className="text-warning">
            {upload.leftOutRows} more {upload.leftOutRows === 1 ? 'line' : 'lines'} could not be used, for example
            because the date is unclear or the currency isn&apos;t US dollars. Compare with your statement.
          </p>
        )}
      </div>
      <StatementReviewList rows={rows} edits={edits} categories={categories} disabled={isBusy} onEdit={editRow} />
    </ImportFrame>
  );
}

interface ImportFrameProps {
  title: string;
  onClose: () => void;
  busy?: boolean;
  footer: React.ReactNode;
  children: React.ReactNode;
}

function ImportFrame({ title, onClose, busy, footer, children }: ImportFrameProps) {
  return (
    <Dialog title={title} onClose={onClose} busy={busy} wide>
      <div className="min-h-0 flex-1 overflow-auto">{children}</div>
      <div className="flex flex-wrap justify-end gap-2 border-t px-card py-3">{footer}</div>
    </Dialog>
  );
}

function ChooseFile({ onFile }: { onFile: (file: File) => void }) {
  const [refusal, setRefusal] = useState<string | null>(null);
  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    onDropAccepted: ([file]) => onFile(file),
    onDropRejected: ([rejection]) =>
      setRefusal(
        rejection.errors[0]?.code === 'file-too-large'
          ? `The file is larger than ${MAX_FILE_MB} MB`
          : 'Choose one PDF file'
      ),
    accept: { 'application/pdf': ['.pdf'] },
    maxFiles: 1,
    maxSize: MAX_FILE_MB * 1024 * 1024,
  });

  return (
    <div className="p-card">
      <div
        {...getRootProps()}
        className={cn(
          'cursor-pointer rounded-card border border-dashed border-control px-card py-12 text-center transition-colors hover:bg-sunken',
          isDragActive && 'border-accent bg-sunken'
        )}
      >
        <input {...getInputProps()} />
        <Icon name="upload_file" size={24} className="mb-2 text-muted" />
        <p className="text-sm font-medium text-ink">
          {isDragActive ? 'Drop the PDF here' : 'Drop a PDF bank statement here, or click to choose one'}
        </p>
        <p className="mt-1 text-xs text-muted">
          Up to {MAX_FILE_MB} MB. The statement text is sent to OpenAI to pick out the transactions.
        </p>
      </div>
      {refusal && <p role="alert" className="mt-2 text-sm text-danger">{refusal}</p>}
    </div>
  );
}

const UNFINISHED: Partial<Record<ApiStatementUploadSummary['status'], string>> = {
  Parsing: 'Being read',
  PendingReview: 'Ready to review',
};

function UnfinishedImports({ onOpen }: { onOpen: (id: string) => void }) {
  const { data: imports = [] } = useStatementImports();
  const unfinished = imports.filter((item) => UNFINISHED[item.status]);
  if (unfinished.length === 0) return null;

  return (
    <section className="border-t" aria-label="Unfinished imports">
      <h3 className="px-card pt-3 text-xs font-medium text-muted">Unfinished imports</h3>
      <ul className="divide-y text-sm">
        {unfinished.map((item) => (
          <li key={item.id} className="flex items-center justify-between gap-3 px-card py-2.5">
            <div className="min-w-0">
              <p className="truncate font-medium text-ink">{item.originalFileName}</p>
              <p className="text-xs text-muted">{formatDate(item.uploadedAt)}, {UNFINISHED[item.status]?.toLowerCase()}</p>
            </div>
            <Button variant="secondary" size="sm" onClick={() => onOpen(item.id)}>Open</Button>
          </li>
        ))}
      </ul>
    </section>
  );
}
