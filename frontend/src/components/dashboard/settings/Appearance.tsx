'use client';

import Card from '@/components/ui/Card';
import SegmentedControl from '@/components/ui/SegmentedControl';
import { useTheme } from '@/lib/hooks/use-theme';
import { setTheme, type Theme } from '@/lib/theme';
import SettingRow from './SettingRow';

const THEMES: { value: Theme; label: string }[] = [
  { value: 'system', label: 'System' },
  { value: 'light', label: 'Light' },
  { value: 'dark', label: 'Dark' },
];

export default function Appearance() {
  const theme = useTheme();

  return (
    <Card title="Appearance">
      <ul>
        <SettingRow title="Theme" description="Only for this browser. System follows your device.">
          <SegmentedControl label="Theme" options={THEMES} value={theme} onChange={setTheme} />
        </SettingRow>
      </ul>
    </Card>
  );
}
