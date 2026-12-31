import Link from 'next/link';
import Alerts from '@/components/dashboard/settings/Alerts';
import Appearance from '@/components/dashboard/settings/Appearance';
import Profile from '@/components/dashboard/settings/Profile';
import Security from '@/components/dashboard/settings/Security';
import YourData from '@/components/dashboard/settings/YourData';
import PageHeader from '@/components/ui/PageHeader';

export default function SettingsPage() {
  return (
    <div className="mx-auto max-w-3xl">
      <PageHeader title="Settings" />
      <div className="grid gap-4">
        <Profile />
        <Appearance />
        <Alerts />
        <Security />
        <YourData />
      </div>
      <p className="mt-4 flex justify-center gap-4 text-xs text-muted">
        <Link href="/privacy" className="hover:text-ink">Privacy</Link>
        <Link href="/terms" className="hover:text-ink">Terms</Link>
      </p>
    </div>
  );
}
