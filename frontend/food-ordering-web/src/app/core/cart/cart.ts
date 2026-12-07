import { computed, effect, Injectable, signal } from '@angular/core';
import { OrderType } from '../api/api.models';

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
  /** Selected option choice ids (dishes only). */
  selections: number[];
  /** Dish ids picked for each slot (deals only). */
  dealSelections?: DealSlotSelection[];
}

export interface DealSlotSelection {
  slotId: number;
  menuItemIds: number[];
}

const STORAGE_KEY = 'jk.cart.v2'; // v2: deals remember which slot each dish was picked for
const MAX_QTY = 20;

interface StoredCart {
  lines: CartLine[];
  orderType: OrderType;
}

/**
 * Client-side cart, saved in localStorage. Totals here are only a quick estimate for the header;
 * the cart and checkout pages show the server's quote (POST /orders/quote), which is what gets charged.
 */
@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly stored = load();

  readonly lines = signal<CartLine[]>(this.stored.lines);
  readonly orderType = signal<OrderType>(this.stored.orderType);

  readonly count = computed(() => this.lines().reduce((n, l) => n + l.quantity, 0));
  readonly subtotal = computed(() => round(this.lines().reduce((s, l) => s + l.unitPrice * l.quantity, 0)));

  constructor() {
    effect(() => {
      const data: StoredCart = { lines: this.lines(), orderType: this.orderType() };
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(data));
        localStorage.removeItem('jk.cart.v1');
      } catch {
        // Storage full or blocked (private mode): the cart still works for this visit.
      }
    });
  }

  add(line: Omit<CartLine, 'key' | 'quantity'>, quantity = 1): void {
    const choices = line.kind === 'deal'
      ? (line.dealSelections ?? []).map((s) => `${s.slotId}=${s.menuItemIds.join('+')}`).join(';')
      : [...line.selections].sort((a, b) => a - b).join(',');
    const key = `${line.kind}:${line.slug}:${choices}`;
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
  return (
    !!x && typeof x.key === 'string' && typeof x.slug === 'string' && typeof x.unitPrice === 'number' &&
    typeof x.quantity === 'number' && x.quantity > 0 && Array.isArray(x.selections) &&
    (x.kind === 'item' || (x.kind === 'deal' && Array.isArray(x.dealSelections)))
  );
}
