import { HttpClient, httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { OrderType } from './api.models';
import { CartLine } from '../cart/cart';

// Mirrors FoodOrdering.Application.Ordering contracts.

export type PaymentMethod = 'CashOnDelivery' | 'PayAtCounter';
export type OrderStatus = 'Placed' | 'Confirmed' | 'Preparing' | 'ReadyForPickup' | 'OutForDelivery' | 'Completed' | 'Cancelled';

export interface CartLineRequest {
  menuItemSlug: string | null;
  dealSlug: string | null;
  quantity: number;
  optionChoiceIds: number[];
  dealSelections: { slotId: number; menuItemIds: number[] }[] | null;
  notes: string | null;
}

export interface QuoteLine {
  index: number;
  name: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
  details: string[];
  problem: string | null;
}

export interface Quote {
  lines: QuoteLine[];
  orderType: OrderType;
  subtotal: number;
  deliveryFee: number;
  total: number;
  gstAmount: number;
  minimumDeliveryOrder: number;
  amountToFreeDelivery: number | null;
  estimatedMinutes: number;
  canPlaceOrder: boolean;
  issues: string[];
}

export interface Address {
  addressLine: string;
  unitNumber: string | null;
  buildingName: string | null;
  postalCode: string;
}

export interface PlaceOrderRequest {
  orderType: OrderType;
  items: CartLineRequest[];
  contact: { name: string; phoneNumber: string; email: string | null };
  deliveryAddress: Address | null;
  paymentMethod: PaymentMethod;
  notes: string | null;
  expectedTotal: number;
}

export interface OrderConfirmation {
  publicId: string;
  orderNumber: string;
  placedAtUtc: string;
  estimatedReadyAtUtc: string;
  status: OrderStatus;
  orderType: OrderType;
  customerName: string;
  maskedPhone: string;
  deliveryAddress: Address | null;
  paymentMethod: PaymentMethod;
  paymentStatus: string;
  notes: string | null;
  items: { name: string; quantity: number; unitPrice: number; lineTotal: number; details: string[]; notes: string | null }[];
  subtotal: number;
  deliveryFee: number;
  total: number;
  gstAmount: number;
  statusHistory: { status: OrderStatus; changedAtUtc: string }[];
  storePhone: string;
}

const api = `${environment.apiUrl}/orders`;

export function toLineRequests(lines: CartLine[]): CartLineRequest[] {
  return lines.map((l) => ({
    menuItemSlug: l.kind === 'item' ? l.slug : null,
    dealSlug: l.kind === 'deal' ? l.slug : null,
    quantity: l.quantity,
    optionChoiceIds: l.kind === 'item' ? l.selections : [],
    dealSelections: l.kind === 'deal' ? (l.dealSelections ?? []) : null,
    notes: null,
  }));
}

/** Live server quote for the cart; re-fetched whenever the cart or order type changes. Empty cart → no request. */
export const quoteResource = (lines: Signal<CartLine[]>, orderType: Signal<OrderType>) =>
  httpResource<Quote>(() => {
    const items = lines();
    if (items.length === 0) return undefined;
    return { url: `${api}/quote`, method: 'POST', body: { orderType: orderType(), items: toLineRequests(items) } };
  });

export const orderResource = (publicId: Signal<string | undefined>) =>
  httpResource<OrderConfirmation>(() => (publicId() ? `${api}/${encodeURIComponent(publicId()!)}` : undefined));

@Injectable({ providedIn: 'root' })
export class CheckoutApi {
  private readonly http = inject(HttpClient);

  placeOrder(body: PlaceOrderRequest): Observable<OrderConfirmation> {
    return this.http.post<OrderConfirmation>(api, body);
  }
}

/** "OutForDelivery" → "Out for delivery". */
export function statusLabel(status: string): string {
  const spaced = status.replace(/([a-z])([A-Z])/g, '$1 $2').toLowerCase();
  return spaced.charAt(0).toUpperCase() + spaced.slice(1);
}
