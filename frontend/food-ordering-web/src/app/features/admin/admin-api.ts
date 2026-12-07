import { HttpClient, httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { OrderType, SpiceLevel } from '../../core/api/api.models';

// Mirrors FoodOrdering.Application.Admin.* DTOs.

export type OrderStatus = 'Placed' | 'Confirmed' | 'Preparing' | 'ReadyForPickup' | 'OutForDelivery' | 'Completed' | 'Cancelled';
export type PaymentMethod = 'CashOnDelivery' | 'PayAtCounter' | 'Card' | 'PayNow';
export type PaymentStatus = 'Pending' | 'Paid' | 'Failed' | 'Refunded';

export const ORDER_STATUSES: OrderStatus[] = ['Placed', 'Confirmed', 'Preparing', 'ReadyForPickup', 'OutForDelivery', 'Completed', 'Cancelled'];

export interface AdminMenuItem {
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
  displayOrder: number;
  categoryId: number;
  categoryName: string;
  optionGroupIds: number[];
  createdAtUtc: string;
  updatedAtUtc: string | null;
}

export type SaveMenuItem = Omit<AdminMenuItem, 'id' | 'slug' | 'imageUrl' | 'categoryName' | 'createdAtUtc' | 'updatedAtUtc'>;

export interface AdminCategory {
  id: number;
  name: string;
  slug: string;
  isActive: boolean;
  itemCount: number;
}

export interface AdminOptionGroup {
  id: number;
  name: string;
  description: string | null;
  choices: string[];
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface AdminOrderSummary {
  id: number;
  orderNumber: string;
  placedAtUtc: string;
  scheduledForUtc: string | null;
  customerName: string;
  customerPhone: string;
  orderType: OrderType;
  status: OrderStatus;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus;
  total: number;
  itemCount: number;
}

export interface AdminOrderDetail {
  id: number;
  orderNumber: string;
  placedAtUtc: string;
  scheduledForUtc: string | null;
  customerName: string;
  customerPhone: string;
  customerEmail: string | null;
  orderType: OrderType;
  deliveryAddress: { addressLine: string; unitNumber: string | null; buildingName: string | null; postalCode: string } | null;
  status: OrderStatus;
  paymentMethod: PaymentMethod;
  paymentStatus: PaymentStatus;
  notes: string | null;
  subtotal: number;
  deliveryFee: number;
  discount: number;
  total: number;
  gstAmount: number;
  items: {
    name: string;
    isDeal: boolean;
    quantity: number;
    unitPrice: number;
    lineTotal: number;
    notes: string | null;
    options: { groupName: string; choiceName: string; priceAdjustment: number }[];
  }[];
  statusHistory: { status: OrderStatus; changedAtUtc: string; note: string | null }[];
}

export interface OrderFilters {
  status?: OrderStatus;
  orderType?: OrderType;
  search?: string;
  from?: string;
  to?: string;
  page: number;
  pageSize: number;
}

const admin = `${environment.apiUrl}/admin`;

function toParams(obj: object): Record<string, string> {
  const params: Record<string, string> = {};
  for (const [k, v] of Object.entries(obj)) if (v !== undefined && v !== null && v !== '') params[k] = String(v);
  return params;
}

// Resources (must be created in an injection context). The auth interceptor adds the bearer token.
export const adminMenuResource = (q: Signal<{ search?: string; categoryId?: number }>) =>
  httpResource<AdminMenuItem[]>(() => ({ url: `${admin}/menu-items`, params: toParams(q()) }));
export const adminCategoriesResource = () => httpResource<AdminCategory[]>(() => `${admin}/categories`);
export const adminOptionGroupsResource = () => httpResource<AdminOptionGroup[]>(() => `${admin}/option-groups`);
export const adminOrdersResource = (f: Signal<OrderFilters>) =>
  httpResource<Paged<AdminOrderSummary>>(() => ({ url: `${admin}/orders`, params: toParams(f()) }));
export const adminOrderResource = (id: Signal<number | undefined>) =>
  httpResource<AdminOrderDetail>(() => (id() ? `${admin}/orders/${id()}` : undefined));

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);

  getMenuItem(id: number): Observable<AdminMenuItem> {
    return this.http.get<AdminMenuItem>(`${admin}/menu-items/${id}`);
  }

  createMenuItem(body: SaveMenuItem): Observable<AdminMenuItem> {
    return this.http.post<AdminMenuItem>(`${admin}/menu-items`, body);
  }

  updateMenuItem(id: number, body: SaveMenuItem): Observable<AdminMenuItem> {
    return this.http.put<AdminMenuItem>(`${admin}/menu-items/${id}`, body);
  }

  setAvailability(id: number, isAvailable: boolean): Observable<AdminMenuItem> {
    return this.http.patch<AdminMenuItem>(`${admin}/menu-items/${id}/availability`, { isAvailable });
  }

  uploadImage(id: number, file: File): Observable<AdminMenuItem> {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<AdminMenuItem>(`${admin}/menu-items/${id}/image`, form);
  }

  removeImage(id: number): Observable<AdminMenuItem> {
    return this.http.delete<AdminMenuItem>(`${admin}/menu-items/${id}/image`);
  }
}

/** "OutForDelivery" → "Out for delivery". */
export function humanise(value: string): string {
  const spaced = value.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
  return spaced.charAt(0).toUpperCase() + spaced.slice(1);
}

export const STATUS_STYLES: Record<OrderStatus, string> = {
  Placed: 'bg-blue-100 text-blue-800',
  Confirmed: 'bg-indigo-100 text-indigo-800',
  Preparing: 'bg-amber-100 text-amber-900',
  ReadyForPickup: 'bg-teal-100 text-teal-800',
  OutForDelivery: 'bg-purple-100 text-purple-800',
  Completed: 'bg-green-100 text-green-800',
  Cancelled: 'bg-gray-200 text-gray-700',
};
