'use client';

import * as m from 'motion/react-m';
import { useEffect, useRef } from 'react';
import { cn } from '@/lib/utils';
import IconButton from './IconButton';

interface DialogProps {
  title: string;
  onClose: () => void;
  /** Blocks closing while a request is running */
  busy?: boolean;
  wide?: boolean;
  children: React.ReactNode;
}

const CONTROLS = 'a[href], button, input, select, textarea, summary, [tabindex]';

/** Moves from the last control to the first and back, so Tab never reaches the page behind. */
function keepFocusInside(event: KeyboardEvent, panel: HTMLElement) {
  const controls = [...panel.querySelectorAll<HTMLElement>(CONTROLS)].filter(
    (control) => control.tabIndex >= 0 && !control.matches(':disabled') && control.getClientRects().length > 0
  );
  const active = document.activeElement;
  const isOnControl = active !== panel && panel.contains(active);
  const edge = event.shiftKey ? controls[0] : controls.at(-1);
  if (isOnControl && active !== edge) return;

  event.preventDefault();
  (event.shiftKey ? controls.at(-1) : controls[0])?.focus();
}

/**
 * Mount it only while open, inside an AnimatePresence so that it can fade out.
 * It starts on the input with `data-autofocus`, if there is one.
 */
export default function Dialog({ title, onClose, busy = false, wide = false, children }: DialogProps) {
  const panelRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const opener = document.activeElement as HTMLElement | null;
    const start = panelRef.current?.querySelector<HTMLInputElement>('input[data-autofocus]');
    (start ?? panelRef.current)?.focus();
    start?.select();
    return () => opener?.focus();
  }, []);

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !busy) onClose();
      if (event.key === 'Tab' && panelRef.current) keepFocusInside(event, panelRef.current);
    };
    document.addEventListener('keydown', onKeyDown);
    return () => document.removeEventListener('keydown', onKeyDown);
  }, [busy, onClose]);

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <m.div
        initial={{ opacity: 0 }}
        animate={{ opacity: 1 }}
        exit={{ opacity: 0 }}
        className="absolute inset-0 bg-scrim"
        onClick={() => !busy && onClose()}
      />
      <m.div
        ref={panelRef}
        initial={{ opacity: 0, y: 8 }}
        animate={{ opacity: 1, y: 0 }}
        exit={{ opacity: 0, y: 8 }}
        role="dialog"
        aria-modal="true"
        aria-label={title}
        tabIndex={-1}
        className={cn(
          'relative flex max-h-full w-full flex-col rounded-card border bg-surface outline-none',
          wide ? 'max-w-3xl' : 'max-w-md'
        )}
      >
        <div className="flex items-center justify-between border-b py-2 pl-card pr-2">
          <h2 className="text-sm font-semibold text-ink">{title}</h2>
          <IconButton icon="close" label="Close" onClick={onClose} disabled={busy} />
        </div>
        {children}
      </m.div>
    </div>
  );
}
