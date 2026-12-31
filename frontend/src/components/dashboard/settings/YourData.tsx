'use client';

import { AnimatePresence } from 'motion/react';
import { useState } from 'react';
import Button from '@/components/ui/Button';
import Card from '@/components/ui/Card';
import Dialog from '@/components/ui/Dialog';
import Field from '@/components/ui/Field';
import SettingRow from './SettingRow';
import { useDeleteAccount, useExportData } from '@/lib/hooks/use-identity';

const CONFIRMATION = 'DELETE';

export default function YourData() {
  const [isDeleting, setIsDeleting] = useState(false);
  const exportData = useExportData();

  return (
    <Card title="Your data">
      <ul className="divide-y">
        <SettingRow title="Download a copy" description="Everything SpendBear stores about you, as a JSON file.">
          <Button variant="secondary" size="sm" onClick={() => exportData.mutate()} disabled={exportData.isPending}>
            {exportData.isPending ? 'Preparing...' : 'Download'}
          </Button>
        </SettingRow>
        <SettingRow title="Delete your account" description="Removes all your data and your login. This cannot be undone.">
          <Button variant="danger" size="sm" onClick={() => setIsDeleting(true)}>
            Delete account
          </Button>
        </SettingRow>
      </ul>
      <AnimatePresence>{isDeleting && <DeleteAccountDialog onClose={() => setIsDeleting(false)} />}</AnimatePresence>
    </Card>
  );
}

function DeleteAccountDialog({ onClose }: { onClose: () => void }) {
  const [typed, setTyped] = useState('');
  const deleteAccount = useDeleteAccount();
  // Stays busy after success too, until the browser leaves the page
  const isBusy = deleteAccount.isPending || deleteAccount.isSuccess;

  return (
    <Dialog title="Delete your account" onClose={onClose} busy={isBusy}>
      <form
        onSubmit={(event) => {
          event.preventDefault();
          if (typed === CONFIRMATION && !isBusy) deleteAccount.mutate();
        }}
      >
        <div className="space-y-3 p-card">
          <p className="text-sm text-muted">
            Your transactions, budgets, categories, alerts, imported statements and login are deleted
            right away and cannot be recovered. Download a copy first if you want to keep them.
          </p>
          <Field label={`Type ${CONFIRMATION} to confirm`}>
            <input
              type="text"
              value={typed}
              onChange={(event) => setTyped(event.target.value)}
              className="field"
              autoComplete="off"
            />
          </Field>
        </div>
        <div className="flex justify-end gap-2 border-t px-card py-3">
          <Button variant="secondary" size="sm" onClick={onClose} disabled={isBusy}>
            Cancel
          </Button>
          <Button type="submit" variant="danger" size="sm" disabled={typed !== CONFIRMATION || isBusy}>
            {isBusy ? 'Deleting...' : 'Delete everything'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
