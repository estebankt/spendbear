import { auth0 } from '@/lib/auth0';
import { redirect } from 'next/navigation';
import Sidebar from '@/components/dashboard/Sidebar';
import MobileNav from '@/components/dashboard/MobileNav';
import AuthGuard from '@/components/providers/AuthGuard';
import ImportProvider from '@/components/providers/ImportProvider';

export default async function DashboardLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  const session = await auth0.getSession();

  if (!session?.user) {
    redirect('/auth/login');
  }

  return (
    <div data-density="compact" className="flex h-dvh flex-col overflow-hidden md:flex-row">
      <Sidebar user={session.user} />

      <main className="min-h-0 min-w-0 flex-1 overflow-y-auto scroll-pt-section px-gutter py-section">
        <AuthGuard>
          <ImportProvider>{children}</ImportProvider>
        </AuthGuard>
      </main>

      <MobileNav />
    </div>
  );
}
