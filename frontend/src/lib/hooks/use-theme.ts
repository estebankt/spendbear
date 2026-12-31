import { useSyncExternalStore } from 'react';
import { applyTheme, CHANGED, readTheme, type Theme } from '@/lib/theme';

function subscribe(onChange: () => void) {
  const onStorage = () => {
    applyTheme();
    onChange();
  };
  window.addEventListener('storage', onStorage);
  window.addEventListener(CHANGED, onChange);
  return () => {
    window.removeEventListener('storage', onStorage);
    window.removeEventListener(CHANGED, onChange);
  };
}

export const useTheme = (): Theme => useSyncExternalStore(subscribe, readTheme, () => 'system');
