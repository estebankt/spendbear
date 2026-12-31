import { Geist, Geist_Mono } from 'next/font/google';
import localFont from 'next/font/local';

export const sans = Geist({
  subsets: ['latin'],
  variable: '--font-geist-sans',
  display: 'swap',
});

export const mono = Geist_Mono({
  subsets: ['latin'],
  variable: '--font-geist-mono',
  display: 'swap',
});

/**
 * Material Symbols Outlined (Apache 2.0), cut down to the icons we use.
 * To add one, request this URL with every icon name in alphabetical order and
 * save the woff2 it points to over the file below:
 * https://fonts.googleapis.com/css2?family=Material+Symbols+Outlined:opsz,wght,FILL,GRAD@20,400,0,0&icon_names=add,arrow_forward,...
 * Names in use: `icon` values in lib/category-look.ts and lib/constants.ts (NAV_ITEMS),
 * plus every <Icon name="..." />.
 */
export const icons = localFont({
  src: './fonts/material-symbols-subset.woff2',
  variable: '--font-icons',
  display: 'block',
  adjustFontFallback: false,
});
