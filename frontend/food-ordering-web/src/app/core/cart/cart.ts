import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { OrderType } from '../api/api.models';
import { StoreInfoService } from '../store/store-info';

export interface CartLine {
  /** Same dish with the same choices shares a key, so adding it again bumps the quantity. */
  key: string;
  kind: 'item' | 'deal';
  slug: string;
  name: string;
  /** Unit price including option adjustments, SGD incl. GST. */
  unitPrice: number;
  quantity: number;
  /** Human-readable choices, e.g. "Spice level: Hot". */
  details: string[];
  /** Selected option choice ids (items) or dish ids per slot (deals), for checkout later. */
  selections: number[];
}

const STORAGE_KEY = 'jk.cart.v1';
const MAX_QTY = 20;

interface StoredCart {
  lines: CartLine[];
  orderType: OrderType;
}

/**
 * Client-side cart. Totals here are an estimate for display: the server will re-price
 * the order at checkout (Phase 6), so nothing here is trusted for payment.
 */
@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly store = inject(StoreInfoService);
  private readonly stored = load();

  readonly lines = signal<CartLine[]>(this.stored.lines);
  readonly orderType = signal<OrderType>(this.stored.orderType);

  readonly count = computed(() => this.lines().reduce((n, l) => n + l.quantity, 0));
  readonly subtotal = computed(() => round(this.lines().reduce((s, l) => s + l.unitPrice * l.quantity, 0)));

  readonly deliveryFee = computed(() => {
    const info = this.store.info();
    if (!info || this.orderType() !== 'Delivery' || this.count() === 0) return 0;
    const free = info.freeDeliveryThreshold;
    return free !== null && this.subtotal() >= free ? 0 : info.deliveryFee;
  });

  readonly total = computed(() => round(this.subtotal() + this.deliveryFee()));

  /** GST already included in the total (prices are GST-inclusive). */
  readonly gstIncluded = computed(() => {
    const rate = this.store.info()?.gstRate ?? 0.09;
    return round((this.total() * rate) / (1 + rate));
  });

  /** How much more is needed to reach the delivery minimum, or 0. */
  readonly shortOfMinimum = computed(() => {
    const info = this.store.info();
    if (!info || this.orderType() !== 'Delivery') return 0;
    return Math.max(0, round(info.minimumDeliveryOrder - this.subtotal()));
  });

  /** How much more is needed for free delivery, or null if not applicable. */
  readonly shortOfFreeDelivery = computed(() => {
    const info = this.store.info();
    if (!info || this.orderType() !== 'Delivery' || info.freeDeliveryThreshold === null) return null;
    const gap = round(info.freeDeliveryThreshold - this.subtotal());
    return gap > 0 ? gap : null;
  });

  constructor() {
    effect(() => {
      const data: StoredCart = { lines: this.lines(), orderType: this.orderType() };
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(data));
      } catch {
        // Storage full or blocked (private mode): the cart still works for this visit.
      }
    });
  }

  add(line: Omit<CartLine, 'key' | 'quantity'>, quantity = 1): void {
    const key = `${line.kind}:${line.slug}:${[...line.selections].sort((a, b) => a - b).join(',')}`;
    this.lines.update((lines) => {
      const existing = lines.find((l) => l.key === key);
      if (existing) {
        return lines.map((l) => (l.key === key ? { ...l, quantity: Math.min(MAX_QTY, l.quantity + quantity) } : l));
      }
      return [...lines, { ...line, key, quantity: Math.min(MAX_QTY, quantity) }];
    });
  }

  setQuantity(key: string, quantity: number): void {
    if (quantity <= 0) return this.remove(key);
    this.lines.update((lines) => lines.map((l) => (l.key === key ? { ...l, quantity: Math.min(MAX_QTY, quantity) } : l)));
  }

  remove(key: string): void {
    this.lines.update((lines) => lines.filter((l) => l.key !== key));
  }

  clear(): void {
    this.lines.set([]);
  }
}

function round(n: number): number {
  return Math.round(n * 100) / 100;
}

function load(): StoredCart {
  const empty: StoredCart = { lines: [], orderType: 'Delivery' };
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return empty;
    const parsed = JSON.parse(raw) as Partial<StoredCart>;
    return {
      lines: Array.isArray(parsed.lines) ? parsed.lines.filter(isLine) : [],
      orderType: parsed.orderType === 'Pickup' ? 'Pickup' : 'Delivery',
    };
  } catch {
    return empty;
  }
}

function isLine(l: unknown): l is CartLine {
  const x = l as CartLine;
  return !!x && typeof x.key === 'string' && typeof x.unitPrice === 'number' && typeof x.quantity === 'number' && x.quantity > 0;
}
