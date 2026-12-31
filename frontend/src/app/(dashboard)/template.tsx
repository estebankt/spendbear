'use client';

import * as m from 'motion/react-m';
import { useLayoutEffect, useRef } from 'react';

/** Fades each page in, from its top. Next.js makes a new template for every page, unlike a layout. */
export default function DashboardTemplate({ children }: { children: React.ReactNode }) {
  const ref = useRef<HTMLDivElement>(null);

  // Not the window but <main> scrolls, and Next.js leaves that where the last page was
  useLayoutEffect(() => {
    ref.current?.closest('main')?.scrollTo(0, 0);
  }, []);

  // Only the opacity: a moved page would also move the dialogs inside it
  return (
    <m.div ref={ref} initial={{ opacity: 0 }} animate={{ opacity: 1 }}>
      {children}
    </m.div>
  );
}
