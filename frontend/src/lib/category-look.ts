import type { ApiCategory } from '@/lib/api/types';

/** Muted tints for category icons. The API stores the names, and refuses any other. */
export const TINTS = {
  clay: '#b0705a',
  steel: '#4f82a0',
  olive: '#94803f',
  mauve: '#8872a8',
  teal: '#4c8b84',
  green: '#5a8a5c',
  gray: '#80827b',
};

export type Tint = keyof typeof TINTS;

export interface CategoryLook {
  icon: string;
  color: string;
}

const SYSTEM_CATEGORIES: Record<string, CategoryLook> = {
  // Food & Drink (clay)
  'Groceries': { icon: 'shopping_cart', color: TINTS.clay },
  'Dining Out': { icon: 'restaurant', color: TINTS.clay },
  'Fast Food': { icon: 'fastfood', color: TINTS.clay },
  'Coffee/Tea': { icon: 'coffee', color: TINTS.clay },
  'Alcohol/Bars': { icon: 'wine_bar', color: TINTS.clay },

  // Transportation & Travel (steel)
  'Gas/Fuel': { icon: 'local_gas_station', color: TINTS.steel },
  'Public Transit': { icon: 'directions_bus', color: TINTS.steel },
  'Rideshare/Taxi': { icon: 'local_taxi', color: TINTS.steel },
  'Parking': { icon: 'local_parking', color: TINTS.steel },
  'Vehicle Maintenance': { icon: 'car_repair', color: TINTS.steel },
  'Travel': { icon: 'flight', color: TINTS.steel },

  // Housing & Utilities (olive)
  'Rent/Mortgage': { icon: 'home', color: TINTS.olive },
  'Utilities': { icon: 'bolt', color: TINTS.olive },
  'Internet/Phone': { icon: 'wifi', color: TINTS.olive },
  'Insurance': { icon: 'security', color: TINTS.olive },
  'Home Goods': { icon: 'chair', color: TINTS.olive },
  'Home Office': { icon: 'desk', color: TINTS.olive },
  'Education': { icon: 'school', color: TINTS.olive },

  // Lifestyle, Shopping & Entertainment (mauve)
  'Entertainment': { icon: 'movie', color: TINTS.mauve },
  'Subscriptions': { icon: 'autorenew', color: TINTS.mauve },
  'Electronics': { icon: 'devices', color: TINTS.mauve },
  'Clothing': { icon: 'checkroom', color: TINTS.mauve },
  'Hobbies': { icon: 'palette', color: TINTS.mauve },
  'Gifts/Donations': { icon: 'volunteer_activism', color: TINTS.mauve },

  // Health & Care (teal)
  'Healthcare': { icon: 'medical_services', color: TINTS.teal },
  'Personal Care': { icon: 'face', color: TINTS.teal },
  'Fitness': { icon: 'fitness_center', color: TINTS.teal },
  'Pet Care': { icon: 'pets', color: TINTS.teal },

  // Income (green)
  'Salary': { icon: 'payments', color: TINTS.green },
  'Side Hustle Income': { icon: 'monetization_on', color: TINTS.green },
  'Freelance Work': { icon: 'work', color: TINTS.green },
};

export const DEFAULT_ICON = 'category';
export const DEFAULT_TINT: Tint = 'gray';

/** Icons a customer can choose from. Each must be in the icon font, see app/fonts.ts. */
export const CATEGORY_ICONS = [DEFAULT_ICON, ...Object.values(SYSTEM_CATEGORIES).map((look) => look.icon)];

export function categoryLook(category?: Pick<ApiCategory, 'name' | 'icon' | 'color'>): CategoryLook {
  const known = category && SYSTEM_CATEGORIES[category.name];
  return {
    icon: category?.icon ?? known?.icon ?? DEFAULT_ICON,
    color: TINTS[category?.color as Tint] ?? known?.color ?? TINTS[DEFAULT_TINT],
  };
}
