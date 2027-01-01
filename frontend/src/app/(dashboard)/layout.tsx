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
    <AuthGuard sidebar={<Sidebar user={session.user} />} mobileNav={<MobileNav />}>
      <ImportProvider>{children}</ImportProvider>
    </AuthGuard>
  );
}
