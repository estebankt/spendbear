import { auth0 } from '@/lib/auth0';
import DashboardHeader from '@/components/dashboard/DashboardHeader';
import KPICards from '@/components/dashboard/KPICards';
import RecentTransactions from '@/components/dashboard/RecentTransactions';
import MonthlyBreakdown from '@/components/dashboard/MonthlyBreakdown';
import TopBudgets from '@/components/dashboard/TopBudgets';

export default async function DashboardPage() {
  const session = await auth0.getSession();

  if (!session?.user) {
    return null;
  }

  return (
    <div className="mx-auto max-w-7xl">
      <DashboardHeader user={session.user} />

      <KPICards />

      <div className="grid items-start gap-4 lg:grid-cols-3">
        <div className="grid gap-4 lg:col-span-2">
          <RecentTransactions />
          <MonthlyBreakdown />
        </div>
        <TopBudgets />
      </div>
    </div>
  );
}
