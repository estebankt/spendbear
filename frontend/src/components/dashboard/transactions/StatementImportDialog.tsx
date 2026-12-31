'use client';

import { useState, useCallback } from 'react';
import { useDropzone } from 'react-dropzone';
import { useCategories } from '@/lib/hooks/use-categories';
import {
  useUploadStatement,
  useStatementImportPolling,
  useUpdateCategories,
  useConfirmImport,
  useCancelImport,
} from '@/lib/hooks/use-statement-import';
import Button from '@/components/ui/Button';
import Dialog from '@/components/ui/Dialog';
import Icon from '@/components/ui/Icon';
import { SkeletonRows } from '@/components/ui/Skeleton';
import StateMessage from '@/components/ui/StateMessage';
import { formatCalendarDate } from '@/lib/dates';
import { cn, formatCurrency } from '@/lib/utils';
import type { ApiParsedTransaction, ApiStatementUpload } from '@/lib/api/types';

interface StatementImportDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

type Step = 'upload' | 'processing' | 'review' | 'complete';

export default function StatementImportDialog({
  open,
  onOpenChange,
}: StatementImportDialogProps) {
  const [uploadId, setUploadId] = useState<string | null>(null);
  const [directUploadData, setDirectUploadData] = useState<ApiStatementUpload | null>(null);
  const [categoryEdits, setCategoryEdits] = useState<Record<string, string>>({});
  const [manualStep, setManualStep] = useState<Step | null>(null);
  const [importedCount, setImportedCount] = useState(0);

  const { data: categories = [] } = useCategories();

  // Reset state and close dialog
  const handleClose = useCallback(() => {
    onOpenChange(false);
    // Reset state after a brief delay to allow animation
    setTimeout(() => {
      setManualStep(null);
      setUploadId(null);
      setDirectUploadData(null);
      setCategoryEdits({});
      setImportedCount(0);
    }, 150);
  }, [onOpenChange]);

  const uploadMutation = useUploadStatement();

  // Only use polling if we need to wait for processing (status is Uploading or Parsing)
  const needsPolling = directUploadData?.status === 'Uploading' || directUploadData?.status === 'Parsing';
  const { data: polledData } = useStatementImportPolling(needsPolling ? uploadId : null);

  // Use direct upload data first, fall back to polled data
  const uploadData = polledData || directUploadData;

  const updateCategoriesMutation = useUpdateCategories();
  const confirmMutation = useConfirmImport();
  const cancelMutation = useCancelImport();

  // Derive step from state - no useEffect needed
  const step: Step = (() => {
    if (manualStep) return manualStep;
    if (!uploadId && !uploadMutation.isPending) return 'upload';
    if (uploadMutation.isPending) return 'processing';
    if (!uploadData) return 'processing';
    if (uploadData.status === 'Uploading' || uploadData.status === 'Parsing') {
      return 'processing';
    }
    if (uploadData.status === 'Confirmed') return 'complete';
    if (uploadData.status === 'PendingReview' || uploadData.status === 'Failed') {
      return 'review';
    }
    return 'upload';
  })();

  const onDrop = useCallback(
    (acceptedFiles: File[]) => {
      const file = acceptedFiles[0];
      if (!file) return;

      uploadMutation.mutate(file, {
        onSuccess: (data) => {
          console.log('[DIALOG] Upload success, data:', data.status);
          setUploadId(data.id);
          setDirectUploadData(data);
        },
      });
    },
    [uploadMutation]
  );

  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    onDrop,
    accept: {
      'application/pdf': ['.pdf'],
    },
    maxFiles: 1,
    disabled: uploadMutation.isPending,
  });

  const handleCategoryChange = (transactionId: string, categoryId: string) => {
    setCategoryEdits((prev) => ({
      ...prev,
      [transactionId]: categoryId,
    }));
  };

  const getCategoryForTransaction = (transaction: ApiParsedTransaction) => {
    return (
      categoryEdits[transaction.id] ||
      transaction.confirmedCategoryId ||
      transaction.suggestedCategoryId
    );
  };

  const handleConfirm = async () => {
    if (!uploadId || !uploadData) return;

    // Build category updates from edits
    const updates = Object.entries(categoryEdits).map(
      ([parsedTransactionId, newCategoryId]) => ({
        parsedTransactionId,
        newCategoryId,
      })
    );

    // Update categories if there are changes
    if (updates.length > 0) {
      await updateCategoriesMutation.mutateAsync({ id: uploadId, input: { updates } });
    }

    // Confirm the import
    confirmMutation.mutate(uploadId, {
      onSuccess: () => {
        setImportedCount(uploadData.parsedTransactions.length);
        setManualStep('complete');
      },
    });
  };

  const handleCancel = () => {
    if (uploadId) {
      cancelMutation.mutate(uploadId);
    }
    handleClose();
  };

  const isPending =
    uploadMutation.isPending ||
    updateCategoriesMutation.isPending ||
    confirmMutation.isPending ||
    cancelMutation.isPending;

  if (!open) return null;

  const titles: Record<Step, string> = {
    upload: 'Import a statement',
    processing: 'Reading your statement',
    review: 'Review transactions',
    complete: 'Import complete',
  };

  return (
    <Dialog title={titles[step]} onClose={handleClose} busy={isPending} wide>
      {/* Content */}
      <div className="min-h-0 flex-1 overflow-auto">
        {/* Upload Step */}
        {step === 'upload' && (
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
                The statement text is sent to OpenAI to pick out the transactions.
              </p>
            </div>
          </div>
        )}

        {/* Processing Step */}
        {step === 'processing' && (
          <>
            <p className="px-card pt-card text-sm text-muted">
              Picking out transactions and suggesting a category for each.
            </p>
            <SkeletonRows rows={5} label="Reading your statement" />
          </>
        )}

        {/* Review Step */}
        {step === 'review' && uploadData && (
          <>
            {uploadData.status === 'Failed' ? (
              <StateMessage
                kind="error"
                title="The statement could not be read"
                description={uploadData.errorMessage || 'An unknown error occurred'}
              />
            ) : (
              <>
                <p className="break-words px-card py-3 text-sm text-muted">
                  Found {uploadData.parsedTransactions.length} transactions in{' '}
                  <span className="text-ink">{uploadData.originalFileName}</span>
                  {uploadData.statementMonth && uploadData.statementYear && (
                    <> for {uploadData.statementMonth}/{uploadData.statementYear}</>
                  )}
                  . Nothing joins your ledger until you import.
                </p>

                <ul className="divide-y border-t text-[13px]">
                  {uploadData.parsedTransactions.map((transaction) => (
                    <li
                      key={transaction.id}
                      className="grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-1.5 px-card py-2 sm:grid-cols-[5.5rem_1fr_6rem_12rem]"
                    >
                      <span className="order-3 text-muted sm:order-none">
                        {formatCalendarDate(transaction.date)}
                      </span>
                      <span className="truncate font-medium text-ink">{transaction.description}</span>
                      <span className="text-right font-medium text-ink">
                        {formatCurrency(transaction.amount)}
                      </span>
                      <select
                        aria-label={`Category for ${transaction.description}`}
                        value={getCategoryForTransaction(transaction)}
                        onChange={(e) => handleCategoryChange(transaction.id, e.target.value)}
                        className="field order-4 max-w-48 sm:order-none"
                      >
                        {categories.map((cat) => (
                          <option key={cat.id} value={cat.id}>
                            {cat.name}
                          </option>
                        ))}
                      </select>
                    </li>
                  ))}
                </ul>
              </>
            )}
          </>
        )}

        {/* Complete Step */}
        {step === 'complete' && (
          <StateMessage
            kind="empty"
            title={`${importedCount} transactions imported`}
            description="They are in your ledger now."
          />
        )}
      </div>

      {/* Footer Actions */}
      <div className="flex justify-end gap-2 border-t px-card py-3">
        {step === 'upload' && (
          <Button variant="secondary" size="sm" onClick={handleClose}>
            Cancel
          </Button>
        )}

        {step === 'processing' && (
          <Button variant="secondary" size="sm" onClick={handleCancel} disabled={cancelMutation.isPending}>
            {cancelMutation.isPending ? 'Cancelling...' : 'Cancel'}
          </Button>
        )}

        {step === 'review' && uploadData?.status !== 'Failed' && (
          <>
            <Button variant="secondary" size="sm" onClick={handleCancel} disabled={isPending}>
              Cancel
            </Button>
            <Button size="sm" onClick={handleConfirm} disabled={isPending}>
              {confirmMutation.isPending
                ? 'Importing...'
                : `Import ${uploadData?.parsedTransactions.length || 0} transactions`}
            </Button>
          </>
        )}

        {(step === 'complete' || uploadData?.status === 'Failed') && (
          <Button size="sm" onClick={handleClose}>
            Done
          </Button>
        )}
      </div>
    </Dialog>
  );
}
