// Mirrors the backend DTOs in FoodOrdering.Application (camelCase JSON, enums as strings).

export type SpiceLevel = 'None' | 'Mild' | 'Medium' | 'Hot';
export type SelectionType = 'Single' | 'Multiple';
export type OrderType = 'Delivery' | 'Pickup';

export interface Category {
  id: number;
  name: string;
  slug: string;
  description: string | null;
  imageUrl: string | null;
  itemCount: number;
}

export interface MenuItemSummary {
  id: number;
  name: string;
  slug: string;
  description: string | null;
  imageUrl: string | null;
  price: number;
  isVegetarian: boolean;
  isVegan: boolean;
  spiceLevel: SpiceLevel;
  isAvailable: boolean;
  isFeatured: boolean;
  categoryName: string;
  categorySlug: string;
  hasOptions: boolean;
}

export interface OptionChoice {
  id: number;
  name: string;
  priceAdjustment: number;
  isDefault: boolean;
  isAvailable: boolean;
}

export interface OptionGroup {
  id: number;
  name: string;
  description: string | null;
  selectionType: SelectionType;
  minSelections: number;
  maxSelections: number;
  isRequired: boolean;
  choices: OptionChoice[];
}

export interface MenuItemDetail extends Omit<MenuItemSummary, 'hasOptions'> {
  optionGroups: OptionGroup[];
}

export interface DealSummary {
  id: number;
  name: string;
  slug: string;
  description: string | null;
  imageUrl: string | null;
  price: number;
  validToUtc: string | null;
  includes: string[];
}

export interface DealSlotItem {
  id: number;
  name: string;
  slug: string;
  imageUrl: string | null;
  isVegetarian: boolean;
  isVegan: boolean;
  spiceLevel: SpiceLevel;
  isAvailable: boolean;
  hasOptions: boolean;
}

export interface DealSlot {
  id: number;
  name: string;
  quantity: number;
  eligibleItems: DealSlotItem[];
}

export interface DealDetail extends Omit<DealSummary, 'includes'> {
  slots: DealSlot[];
}

export interface OpeningHours {
  dayOfWeek: string;
  opensAt: string;
  closesAt: string;
  isClosed: boolean;
}

export interface StoreInfo {
  storeName: string;
  phoneNumber: string;
  email: string;
  addressLine: string;
  postalCode: string;
  gstRate: number;
  pricesIncludeGst: boolean;
  deliveryFee: number;
  freeDeliveryThreshold: number | null;
  minimumDeliveryOrder: number;
  pickupPrepMinutes: number;
  deliveryEstimateMinutes: number;
  isAcceptingOrders: boolean;
  isOpenNow: boolean;
  openingHours: OpeningHours[];
}

export interface MenuFilters {
  category?: string;
  vegetarian?: boolean;
  vegan?: boolean;
  maxSpice?: SpiceLevel;
  featured?: boolean;
  search?: string;
}

/** RFC 7807 problem body returned by the API on errors. */
export interface ApiProblem {
  title?: string;
  detail?: string;
  status?: number;
  code?: string;
  correlationId?: string;
}
