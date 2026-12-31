'use client';

import { AnimatePresence } from 'motion/react';
import * as m from 'motion/react-m';
import { createContext, useContext, useState } from 'react';
import StatementImportDialog from '@/components/dashboard/transactions/StatementImportDialog';
import Button from '@/components/ui/Button';
import Icon from '@/components/ui/Icon';
import IconButton from '@/components/ui/IconButton';
import type { ApiStatementUploadSummary } from '@/lib/api/types';
import { isParsing, useStatementImports } from '@/lib/hooks/use-statement-import';

const ImportContext = createContext<(id?: string) => void>(() => {});

/** Opens the import window, for a new file or to go on with an import. */
export const useImport = () => useContext(ImportContext);

/** Keeps the import window and its progress available on every page. */
export default function ImportProvider({ children }: { children: React.ReactNode }) {
  const [dialog, setDialog] = useState<{ id: string | null } | null>(null);
  const { data: imports = [] } = useStatementImports();

  // Imports that were being read during this visit. Older ones are listed in the import window
  const [watched, setWatched] = useState<string[]>([]);
  const started = imports.filter((item) => isParsing(item.status) && !watched.includes(item.id));
  if (started.length > 0) setWatched([...watched, ...started.map((item) => item.id)]);

  const forget = (id: string) => setWatched((ids) => ids.filter((other) => other !== id));
  const open = (id?: string) => {
    if (id) forget(id);
    setDialog({ id: id ?? null });
  };

  const shown = imports.filter(
    ({ id, status }) => watched.includes(id) && (isParsing(status) || status === 'PendingReview' || status === 'Failed')
  );

  return (
    <ImportContext.Provider value={open}>
      {children}
      <AnimatePresence>
        {dialog && <StatementImportDialog initialId={dialog.id} onClose={() => setDialog(null)} />}
      </AnimatePresence>
      <div role="status" className="fixed bottom-[calc(4rem+env(safe-area-inset-bottom))] right-4 z-30 w-[calc(100vw-2rem)] max-w-sm space-y-2 md:bottom-4">
        <AnimatePresence>
          {!dialog && shown.map((item) => (
            <ImportNotice key={item.id} item={item} onOpen={() => open(item.id)} onDismiss={() => forget(item.id)} />
          ))}
        </AnimatePresence>
      </div>
    </ImportContext.Provider>
  );
}

interface ImportNoticeProps {
  item: ApiStatementUploadSummary;
  onOpen: () => void;
  onDismiss: () => void;
}

function ImportNotice({ item, onOpen, onDismiss }: ImportNoticeProps) {
  const name = <span className="break-all">{item.originalFileName}</span>;

  if (isParsing(item.status)) {
    return (
      <Notice icon={<Icon name="progress_activity" className="animate-spin text-accent" />} text={<>Reading {name}</>}>
        <Button variant="ghost" size="sm" onClick={onOpen}>Show</Button>
      </Notice>
    );
  }

  const failed = item.status === 'Failed';
  return (
    <Notice
      icon={<Icon name={failed ? 'error' : 'check'} className={failed ? 'text-danger' : 'text-accent'} />}
      text={<>{name} {failed ? 'could not be read' : 'is ready to review'}</>}
    >
      <Button variant="secondary" size="sm" onClick={onOpen}>{failed ? 'Show' : 'Review'}</Button>
      <IconButton icon="close" label="Dismiss" onClick={onDismiss} />
    </Notice>
  );
}

function Notice({ icon, text, children }: { icon: React.ReactNode; text: React.ReactNode; children: React.ReactNode }) {
  return (
    <m.div
      initial={{ opacity: 0, y: 8 }}
      animate={{ opacity: 1, y: 0 }}
      exit={{ opacity: 0, y: 8 }}
      className="flex items-center gap-2.5 rounded-card border border-control bg-surface py-2 pl-3 pr-2 text-[13px] text-ink"
    >
      {icon}
      <p className="min-w-0 flex-1">{text}</p>
      {children}
    </m.div>
  );
}
