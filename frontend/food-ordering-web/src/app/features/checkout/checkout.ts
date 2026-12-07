import { CurrencyPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { describeError } from '../../core/api/catalogue-api';
import { CheckoutApi, PlaceOrderRequest, quoteResource, toLineRequests } from '../../core/api/checkout-api';
import { CartService } from '../../core/cart/cart';
import { OrderSummary } from '../cart/order-summary';

interface CheckoutForm {
  name: string;
  phone: string;
  email: string;
  addressLine: string;
  unitNumber: string;
  buildingName: string;
  postalCode: string;
  notes: string;
}

const INPUT = 'mt-1 w-full rounded-lg bg-white px-3 py-2 ring-1 outline-none focus:ring-2 focus:ring-brand-500';

@Component({
  selector: 'app-checkout',
  imports: [RouterLink, CurrencyPipe, OrderSummary],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-5xl px-4 py-8">
      <a routerLink="/cart" class="text-sm font-medium text-brand-700 hover:underline">← Back to cart</a>
      <h1 class="mt-2 font-display text-3xl font-bold">Checkout</h1>

      @if (cart.count() === 0) {
        <p class="mt-8 rounded-2xl bg-white p-8 text-center ring-1 ring-brand-100">
          Your cart is empty. <a routerLink="/menu" class="font-semibold text-brand-700 hover:underline">Browse the menu</a>
        </p>
      } @else {
        <form class="mt-6 grid gap-8 lg:grid-cols-[1fr_22rem]" (submit)="$event.preventDefault(); placeOrder()" novalidate>
          <div class="space-y-6">
            @if (formError()) {
              <p class="rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ formError() }}</p>
            }

            <!-- Order type -->
            <section class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
              <h2 class="font-display text-lg font-semibold">How would you like your order?</h2>
              <div class="mt-3 grid grid-cols-2 gap-3" role="radiogroup" aria-label="Order type">
                @for (t of types; track t.value) {
                  <button type="button" role="radio" [attr.aria-checked]="cart.orderType() === t.value" (click)="cart.orderType.set(t.value)"
                    class="rounded-xl p-4 text-left ring-1 transition"
                    [class]="cart.orderType() === t.value ? 'bg-brand-50 ring-2 ring-brand-500' : 'ring-brand-200 hover:bg-brand-50/50'">
                    <span class="block font-semibold">{{ t.label }}</span>
                    <span class="block text-xs text-ink/60">{{ t.hint }}</span>
                  </button>
                }
              </div>
            </section>

            <!-- Contact -->
            <section class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
              <h2 class="font-display text-lg font-semibold">Your details</h2>
              <div class="mt-3 grid gap-4 sm:grid-cols-2">
                <label class="block text-sm font-medium sm:col-span-2">
                  Name <span class="text-red-600">*</span>
                  <input autocomplete="name" maxlength="100" [value]="f().name" (input)="set('name', $event)"
                    [class]="cls('contact.name')" [attr.aria-invalid]="!!err('contact.name')" />
                  @if (err('contact.name'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
                </label>
                <label class="block text-sm font-medium">
                  Mobile number <span class="text-red-600">*</span>
                  <input type="tel" inputmode="tel" autocomplete="tel" placeholder="9123 4567" maxlength="20" [value]="f().phone" (input)="set('phone', $event)"
                    [class]="cls('contact.phoneNumber')" [attr.aria-invalid]="!!err('contact.phoneNumber')" />
                  @if (err('contact.phoneNumber'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
                </label>
                <label class="block text-sm font-medium">
                  Email <span class="font-normal text-ink/50">(optional)</span>
                  <input type="email" autocomplete="email" maxlength="256" [value]="f().email" (input)="set('email', $event)"
                    [class]="cls('contact.email')" [attr.aria-invalid]="!!err('contact.email')" />
                  @if (err('contact.email'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
                </label>
              </div>
            </section>

            <!-- Address -->
            @if (cart.orderType() === 'Delivery') {
              <section class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
                <h2 class="font-display text-lg font-semibold">Delivery address</h2>
                <div class="mt-3 grid gap-4 sm:grid-cols-3">
                  <label class="block text-sm font-medium sm:col-span-3">
                    Street / block <span class="text-red-600">*</span>
                    <input autocomplete="address-line1" placeholder="Blk 123 Ang Mo Kio Ave 3" maxlength="200" [value]="f().addressLine" (input)="set('addressLine', $event)"
                      [class]="cls('deliveryAddress.addressLine')" [attr.aria-invalid]="!!err('deliveryAddress.addressLine')" />
                    @if (err('deliveryAddress.addressLine'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
                  </label>
                  <label class="block text-sm font-medium">
                    Unit no.
                    <input autocomplete="address-line2" placeholder="#05-123" maxlength="20" [value]="f().unitNumber" (input)="set('unitNumber', $event)" [class]="cls('')" />
                  </label>
                  <label class="block text-sm font-medium">
                    Building
                    <input maxlength="100" [value]="f().buildingName" (input)="set('buildingName', $event)" [class]="cls('')" />
                  </label>
                  <label class="block text-sm font-medium">
                    Postal code <span class="text-red-600">*</span>
                    <input inputmode="numeric" autocomplete="postal-code" placeholder="560123" maxlength="6" [value]="f().postalCode" (input)="set('postalCode', $event)"
                      [class]="cls('deliveryAddress.postalCode')" [attr.aria-invalid]="!!err('deliveryAddress.postalCode')" />
                    @if (err('deliveryAddress.postalCode'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
                  </label>
                </div>
              </section>
            }

            <!-- Payment + notes -->
            <section class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
              <h2 class="font-display text-lg font-semibold">Payment</h2>
              <p class="mt-2 flex items-center gap-2 text-sm">
                <span aria-hidden="true">💵</span>
                {{ cart.orderType() === 'Delivery' ? 'Cash on delivery: please have the exact amount ready.' : 'Pay at the counter when you collect.' }}
              </p>
              <label class="mt-4 block text-sm font-medium">
                Notes for the kitchen <span class="font-normal text-ink/50">(optional)</span>
                <textarea rows="2" maxlength="500" placeholder="Allergies, gate code, less oil…" [value]="f().notes" (input)="set('notes', $event)" [class]="cls('notes')"></textarea>
              </label>
            </section>
          </div>

          <!-- Summary -->
          <aside class="h-fit space-y-4 rounded-2xl bg-white p-5 ring-1 ring-brand-100 lg:sticky lg:top-20">
            <h2 class="font-display text-lg font-semibold">Order summary</h2>
            @if (quote.hasValue()) {
              <ul class="space-y-2 text-sm">
                @for (l of quote.value().lines; track l.index) {
                  <li class="flex justify-between gap-3" [class.text-red-700]="l.problem">
                    <span>{{ l.quantity }}× {{ l.name }}
                      @if (l.problem) { <span class="block text-xs">{{ l.problem }}</span> }
                    </span>
                    <span class="shrink-0">{{ l.problem ? '—' : (l.lineTotal | currency: 'SGD' : 'S$') }}</span>
                  </li>
                }
              </ul>
              <div class="border-t border-brand-100 pt-3">
                <app-order-summary [quote]="quote.value()" [updating]="quote.isLoading()" />
              </div>
            } @else if (quote.error()) {
              <p class="rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ errorText(quote.error()) }}
                <button type="button" class="font-semibold underline" (click)="quote.reload()">Retry</button></p>
            } @else {
              <p class="py-6 text-center text-sm text-ink/60" role="status">Calculating…</p>
            }

            <button type="submit" [disabled]="!canSubmit()"
              class="w-full rounded-full bg-brand-500 py-3 font-semibold text-white hover:bg-brand-600 disabled:cursor-not-allowed disabled:opacity-50">
              @if (placing()) { Placing order… } @else if (quote.hasValue()) { Place order · {{ quote.value().total | currency: 'SGD' : 'S$' }} } @else { Place order }
            </button>
            <p class="text-center text-xs text-ink/50">By placing your order you agree to pay the total shown.</p>
          </aside>
        </form>
      }
    </div>
  `,
})
export class Checkout {
  protected readonly cart = inject(CartService);
  private readonly api = inject(CheckoutApi);
  private readonly router = inject(Router);

  protected readonly types = [
    { value: 'Delivery' as const, label: 'Delivery', hint: 'To your door, anywhere in Singapore' },
    { value: 'Pickup' as const, label: 'Self-pickup', hint: 'Collect from our kitchen' },
  ];

  protected readonly quote = quoteResource(this.cart.lines, this.cart.orderType);
  protected readonly errorText = describeError;

  protected readonly f = signal<CheckoutForm>({
    name: '', phone: '', email: '', addressLine: '', unitNumber: '', buildingName: '', postalCode: '', notes: '',
  });
  protected readonly fieldErrors = signal<Record<string, string>>({});
  protected readonly formError = signal<string | null>(null);
  protected readonly placing = signal(false);

  protected readonly canSubmit = computed(
    () => !this.placing() && this.quote.hasValue() && !this.quote.isLoading() && this.quote.value().canPlaceOrder,
  );

  protected set(field: keyof CheckoutForm, e: Event): void {
    const value = (e.target as HTMLInputElement).value;
    this.f.update((v) => ({ ...v, [field]: value }));
  }

  protected err(key: string): string | undefined {
    return this.fieldErrors()[key];
  }

  protected cls(key: string): string {
    return `${INPUT} ${key && this.err(key) ? 'ring-red-400' : 'ring-brand-200'}`;
  }

  protected async placeOrder(): Promise<void> {
    if (!this.canSubmit() || !this.quote.hasValue()) return;
    if (!this.validate()) return;

    const v = this.f();
    const delivery = this.cart.orderType() === 'Delivery';
    const body: PlaceOrderRequest = {
      orderType: this.cart.orderType(),
      items: toLineRequests(this.cart.lines()),
      contact: { name: v.name.trim(), phoneNumber: v.phone.trim(), email: v.email.trim() || null },
      deliveryAddress: delivery
        ? { addressLine: v.addressLine.trim(), unitNumber: v.unitNumber.trim() || null, buildingName: v.buildingName.trim() || null, postalCode: v.postalCode.trim() }
        : null,
      paymentMethod: delivery ? 'CashOnDelivery' : 'PayAtCounter',
      notes: v.notes.trim() || null,
      expectedTotal: this.quote.value().total,
    };

    this.placing.set(true);
    this.formError.set(null);
    try {
      const order = await firstValueFrom(this.api.placeOrder(body));
      this.cart.clear();
      await this.router.navigate(['/order', order.publicId], { replaceUrl: true });
    } catch (e) {
      this.handleError(e);
    } finally {
      this.placing.set(false);
    }
  }

  /** Quick checks before sending; the server validates everything again. */
  private validate(): boolean {
    const v = this.f();
    const errors: Record<string, string> = {};
    if (!v.name.trim()) errors['contact.name'] = 'Enter your name.';
    const digits = v.phone.replace(/[\s\-()+]/g, '').replace(/^65(?=\d{8}$)/, '');
    if (!/^[3689]\d{7}$/.test(digits)) errors['contact.phoneNumber'] = 'Enter a valid Singapore number, e.g. 9123 4567.';
    if (v.email.trim() && !/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(v.email.trim())) errors['contact.email'] = 'Enter a valid email or leave it blank.';
    if (this.cart.orderType() === 'Delivery') {
      if (!v.addressLine.trim()) errors['deliveryAddress.addressLine'] = 'Enter your street address.';
      if (!/^\d{6}$/.test(v.postalCode.trim())) errors['deliveryAddress.postalCode'] = 'Enter a 6-digit postal code.';
    }
    this.fieldErrors.set(errors);
    if (Object.keys(errors).length) {
      this.formError.set('Please check the highlighted fields.');
      return false;
    }
    return true;
  }

  private handleError(e: unknown): void {
    if (e instanceof HttpErrorResponse) {
      if (e.status === 400 && e.error?.errors) {
        const errors: Record<string, string> = {};
        for (const [key, messages] of Object.entries(e.error.errors as Record<string, string[]>)) errors[key] = messages[0];
        this.fieldErrors.set(errors);
        this.formError.set(errors['paymentMethod'] ?? 'Please check the highlighted fields.');
        return;
      }
      if (e.status === 409 || e.status === 422) {
        // Prices, availability or opening hours changed: show the fresh quote and let the customer confirm again.
        this.formError.set(e.error?.detail ?? 'Your order changed. Please review it and try again.');
        this.quote.reload();
        return;
      }
      if (e.status === 429) {
        this.formError.set('Too many attempts. Please wait a minute and try again.');
        return;
      }
    }
    this.formError.set(`We couldn't place your order. ${describeError(e)}`);
  }
}
