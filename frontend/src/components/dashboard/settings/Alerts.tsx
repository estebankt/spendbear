'use client';

import Card from '@/components/ui/Card';
import LoadError from '@/components/ui/LoadError';
import { SkeletonRows } from '@/components/ui/Skeleton';
import Switch from '@/components/ui/Switch';
import type { ApiAlertPreferences } from '@/lib/api/types';
import { useAlertPreferences, useSaveAlertPreferences } from '@/lib/hooks/use-notifications';
import SettingRow from './SettingRow';

const PERCENTAGES = [50, 60, 70, 75, 80, 85, 90, 95];

export default function Alerts() {
  const query = useAlertPreferences();
  const { data: preferences, isLoading } = query;
  const save = useSaveAlertPreferences();

  if (isLoading || !preferences) {
    return (
      <Card title="Alerts">
        {isLoading ? <SkeletonRows rows={3} label="Loading alerts" /> : <LoadError title="Your alerts could not be loaded" query={query} />}
      </Card>
    );
  }

  const change = (part: Partial<ApiAlertPreferences>) => save.mutate({ ...preferences, ...part });
  const percent = preferences.defaultWarningPercent;
  // Another percentage can have been saved through the API
  const percentages = PERCENTAGES.includes(percent) ? PERCENTAGES : [...PERCENTAGES, percent].sort((a, b) => a - b);

  return (
    <Card title="Alerts" description="Shown under the bell in SpendBear">
      <ul className="divide-y">
        <SettingRow title="Near a limit" description="When a budget reaches its warning percentage.">
          <Switch label="Near a limit" checked={preferences.nearLimit} onChange={(nearLimit) => change({ nearLimit })} />
        </SettingRow>
        <SettingRow title="Over a limit" description="When you spend more than a budget allows.">
          <Switch label="Over a limit" checked={preferences.overLimit} onChange={(overLimit) => change({ overLimit })} />
        </SettingRow>
        <SettingRow title="Warn me at" description="Suggested for new budgets. You can change it for each one.">
          <div className="w-24 shrink-0">
            <select
              aria-label="Warn me at"
              value={percent}
              onChange={(event) => change({ defaultWarningPercent: Number(event.target.value) })}
              className="field"
            >
              {percentages.map((value) => (
                <option key={value} value={value}>{value}%</option>
              ))}
            </select>
          </div>
        </SettingRow>
      </ul>
    </Card>
  );
}
