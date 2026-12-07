import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { describeError } from '../../core/api/catalogue-api';
import { quoteResource } from '../../core/api/checkout-api';
import { CartService } from '../../core/cart/cart';
import { OrderSummary } from './order-summary';

@Component({
  selector: 'app-cart-page',
  imports: [RouterLink, CurrencyPipe, OrderSummary],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-5xl px-4 py-8">
      <h1 class="font-display text-3xl font-bold">Your Cart</h1>

      @if (cart.count() === 0) {
        <div class="mt-10 rounded-2xl bg-white p-10 text-center ring-1 ring-brand-100">
          <p class="text-5xl" aria-hidden="true">🛒</p>
          <p class="mt-3 text-lg font-medium">Your cart is empty.</p>
          <div class="mt-5 flex justify-center gap-3">
            <a routerLink="/menu" class="rounded-full bg-brand-500 px-5 py-2 font-semibold text-white hover:bg-brand-600">Browse menu</a>
            <a routerLink="/deals" class="rounded-full border-2 border-brand-500 px-5 py-2 font-semibold text-brand-700 hover:bg-brand-50">See deals</a>
          </div>
        </div>
      } @else {
        <div class="mt-6 grid gap-8 lg:grid-cols-[1fr_22rem]">
          <ul class="divide-y divide-brand-100 rounded-2xl bg-white ring-1 ring-brand-100">
            @for (line of cart.lines(); track line.key; let i = $index) {
              @let q = quoteLine(i);
              <li class="flex flex-wrap items-start gap-4 p-4" [class.bg-red-50]="q?.problem">
                <div class="min-w-0 flex-1">
                  <a [routerLink]="[line.kind === 'deal' ? '/deals' : '/menu', line.slug]" class="font-semibold hover:text-brand-600">{{ line.name }}</a>
                  @if (line.kind === 'deal') { <span class="ml-2 rounded-full bg-brand-100 px-2 py-0.5 text-xs text-brand-800">Deal</span> }
                  @for (d of line.details; track $index) {
                    <p class="text-sm text-ink/60">{{ d }}</p>
                  }
                  @if (q?.problem) {
                    <p class="mt-1 text-sm font-medium text-red-700" role="alert">{{ q!.problem }}</p>
                  } @else {
                    <p class="mt-1 text-sm text-ink/70">{{ (q?.unitPrice ?? line.unitPrice) | currency: 'SGD' : 'S$' }} each</p>
                  }
                </div>
                <div class="flex items-center rounded-full bg-white ring-1 ring-brand-200">
                  <button type="button" class="px-3 py-1" [attr.aria-label]="'Decrease ' + line.name" (click)="cart.setQuantity(line.key, line.quantity - 1)">−</button>
                  <span class="w-7 text-center font-semibold">{{ line.quantity }}</span>
                  <button type="button" class="px-3 py-1" [attr.aria-label]="'Increase ' + line.name" (click)="cart.setQuantity(line.key, line.quantity + 1)">+</button>
                </div>
                <div class="w-24 text-right">
                  <p class="font-semibold">{{ q?.problem ? '—' : ((q?.lineTotal ?? line.unitPrice * line.quantity) | currency: 'SGD' : 'S$') }}</p>
                  <button type="button" class="text-xs text-red-700 hover:underline" (click)="cart.remove(line.key)">Remove</button>
                </div>
              </li>
            }
          </ul>

          <aside class="h-fit space-y-4 rounded-2xl bg-white p-5 ring-1 ring-brand-100">
            <div class="grid grid-cols-2 rounded-full bg-cream p-1 text-sm font-semibold" role="radiogroup" aria-label="Order type">
              <button type="button" role="radio" [attr.aria-checked]="cart.orderType() === 'Delivery'" (click)="cart.orderType.set('Delivery')"
                class="rounded-full py-2" [class]="cart.orderType() === 'Delivery' ? 'bg-brand-500 text-white' : 'text-ink'">Delivery</button>
              <button type="button" role="radio" [attr.aria-checked]="cart.orderType() === 'Pickup'" (click)="cart.orderType.set('Pickup')"
                class="rounded-full py-2" [class]="cart.orderType() === 'Pickup' ? 'bg-brand-500 text-white' : 'text-ink'">Self-Pickup</button>
            </div>

            @if (quote.error()) {
              <p class="rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ errorText(quote.error()) }}
                <button type="button" class="font-semibold underline" (click)="quote.reload()">Retry</button></p>
            } @else if (quote.hasValue()) {
              <app-order-summary [quote]="quote.value()" [updating]="quote.isLoading()" />
            } @else {
              <p class="py-6 text-center text-sm text-ink/60" role="status">Calculating…</p>
            }

            <a routerLink="/checkout" [class.pointer-events-none]="!canCheckout()" [class.opacity-50]="!canCheckout()"
              [attr.aria-disabled]="!canCheckout()" [attr.tabindex]="canCheckout() ? null : -1"
              class="block w-full rounded-full bg-brand-500 py-3 text-center font-semibold text-white hover:bg-brand-600">
              Checkout
            </a>
            <button type="button" class="w-full text-sm text-ink/60 hover:underline" (click)="cart.clear()">Empty cart</button>
          </aside>
        </div>
      }
    </div>
  `,
})
export class CartPage {
  protected readonly cart = inject(CartService);
  protected readonly quote = quoteResource(this.cart.lines, this.cart.orderType);
  protected readonly errorText = describeError;
  protected readonly canCheckout = computed(() => this.quote.hasValue() && !this.quote.isLoading() && this.quote.value().canPlaceOrder);

  protected quoteLine(index: number) {
    return this.quote.hasValue() ? this.quote.value().lines.find((l) => l.index === index) : undefined;
  }
}
