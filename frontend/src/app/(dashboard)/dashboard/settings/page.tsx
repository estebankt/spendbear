import Alerts from '@/components/dashboard/settings/Alerts';
import Appearance from '@/components/dashboard/settings/Appearance';
import Categories from '@/components/dashboard/settings/Categories';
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
        <Categories />
        <Security />
        <YourData />
      </div>
    </div>
  );
}
