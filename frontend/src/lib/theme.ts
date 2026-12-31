export type Theme = 'system' | 'light' | 'dark';

// Kept on the device, not in the account: a phone and a desktop can need different ones
const KEY = 'theme';
export const CHANGED = 'themechange'; // A change in this tab. "storage" only fires in the others

export const THEME_SCRIPT = `try{var t=localStorage.getItem('${KEY}');if(t==='light'||t==='dark')document.documentElement.dataset.theme=t}catch(e){}`;

export function readTheme(): Theme {
  try {
    const stored = localStorage.getItem(KEY);
    return stored === 'light' || stored === 'dark' ? stored : 'system';
  } catch {
    return 'system'; // Storage is blocked
  }
}

export function applyTheme() {
  const theme = readTheme();
  if (theme === 'system') delete document.documentElement.dataset.theme;
  else document.documentElement.dataset.theme = theme;
}

export function setTheme(theme: Theme) {
  try {
    if (theme === 'system') localStorage.removeItem(KEY);
    else localStorage.setItem(KEY, theme);
  } catch {
    return;
  }
  applyTheme();
  window.dispatchEvent(new Event(CHANGED));
}
