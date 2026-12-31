import Button from './Button';
import Dialog from './Dialog';

interface ConfirmDialogProps {
  title: string;
  description: string;
  confirmLabel?: string;
  /** The request is running */
  busy?: boolean;
  onConfirm: () => void;
  onClose: () => void;
}

/** Asks before something is deleted. Mount it only while open. */
export default function ConfirmDialog({
  title,
  description,
  confirmLabel = 'Delete',
  busy = false,
  onConfirm,
  onClose,
}: ConfirmDialogProps) {
  return (
    <Dialog title={title} onClose={onClose} busy={busy}>
      <p className="whitespace-normal break-words p-card text-left text-sm text-muted">{description}</p>
      <div className="flex justify-end gap-2 border-t px-card py-3">
        <Button variant="secondary" size="sm" onClick={onClose} disabled={busy}>
          Cancel
        </Button>
        <Button variant="danger" size="sm" onClick={onConfirm} disabled={busy}>
          {busy ? 'Deleting...' : confirmLabel}
        </Button>
      </div>
    </Dialog>
  );
}
