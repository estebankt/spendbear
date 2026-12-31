import * as m from 'motion/react-m';

/** Fades each page in. Next.js makes a new template for every page, unlike a layout. */
export default function DashboardTemplate({ children }: { children: React.ReactNode }) {
  // Only the opacity: a moved page would also move the dialogs inside it
  return (
    <m.div initial={{ opacity: 0 }} animate={{ opacity: 1 }}>
      {children}
    </m.div>
  );
}
