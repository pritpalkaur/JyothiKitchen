import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartService } from '../../core/cart/cart';
import { StoreInfoService } from '../../core/store/store-info';

@Component({
  selector: 'app-cart-page',
  imports: [RouterLink, CurrencyPipe],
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
          <!-- Lines -->
          <ul class="divide-y divide-brand-100 rounded-2xl bg-white ring-1 ring-brand-100">
            @for (line of cart.lines(); track line.key) {
              <li class="flex flex-wrap items-start gap-4 p-4">
                <div class="min-w-0 flex-1">
                  <a [routerLink]="[line.kind === 'deal' ? '/deals' : '/menu', line.slug]" class="font-semibold hover:text-brand-600">{{ line.name }}</a>
                  @if (line.kind === 'deal') { <span class="ml-2 rounded-full bg-brand-100 px-2 py-0.5 text-xs text-brand-800">Deal</span> }
                  @for (d of line.details; track $index) {
                    <p class="text-sm text-ink/60">{{ d }}</p>
                  }
                  <p class="mt-1 text-sm text-ink/70">{{ line.unitPrice | currency: 'SGD' : 'S$' }} each</p>
                </div>
                <div class="flex items-center rounded-full ring-1 ring-brand-200">
                  <button type="button" class="px-3 py-1" [attr.aria-label]="'Decrease ' + line.name" (click)="cart.setQuantity(line.key, line.quantity - 1)">−</button>
                  <span class="w-7 text-center font-semibold">{{ line.quantity }}</span>
                  <button type="button" class="px-3 py-1" [attr.aria-label]="'Increase ' + line.name" (click)="cart.setQuantity(line.key, line.quantity + 1)">+</button>
                </div>
                <div class="w-24 text-right">
                  <p class="font-semibold">{{ line.unitPrice * line.quantity | currency: 'SGD' : 'S$' }}</p>
                  <button type="button" class="text-xs text-red-700 hover:underline" (click)="cart.remove(line.key)">Remove</button>
                </div>
              </li>
            }
          </ul>

          <!-- Summary -->
          <aside class="h-fit space-y-4 rounded-2xl bg-white p-5 ring-1 ring-brand-100">
            <div class="grid grid-cols-2 rounded-full bg-cream p-1 text-sm font-semibold" role="radiogroup" aria-label="Order type">
              <button type="button" role="radio" [attr.aria-checked]="cart.orderType() === 'Delivery'" (click)="cart.orderType.set('Delivery')"
                class="rounded-full py-2" [class]="cart.orderType() === 'Delivery' ? 'bg-brand-500 text-white' : 'text-ink'">Delivery</button>
              <button type="button" role="radio" [attr.aria-checked]="cart.orderType() === 'Pickup'" (click)="cart.orderType.set('Pickup')"
                class="rounded-full py-2" [class]="cart.orderType() === 'Pickup' ? 'bg-brand-500 text-white' : 'text-ink'">Self-Pickup</button>
            </div>

            @if (store.info(); as info) {
              <p class="text-xs text-ink/60">
                @if (cart.orderType() === 'Delivery') {
                  Delivery in about {{ info.deliveryEstimateMinutes }} min.
                } @else {
                  Ready for pickup in about {{ info.pickupPrepMinutes }} min.
                }
              </p>
            }

            <dl class="space-y-2 text-sm">
              <div class="flex justify-between"><dt>Subtotal</dt><dd>{{ cart.subtotal() | currency: 'SGD' : 'S$' }}</dd></div>
              @if (cart.orderType() === 'Delivery') {
                <div class="flex justify-between">
                  <dt>Delivery fee</dt>
                  <dd>{{ cart.deliveryFee() === 0 ? 'Free' : (cart.deliveryFee() | currency: 'SGD' : 'S$') }}</dd>
                </div>
              }
              <div class="flex justify-between border-t border-brand-100 pt-2 text-base font-bold">
                <dt>Total</dt><dd>{{ cart.total() | currency: 'SGD' : 'S$' }}</dd>
              </div>
              <div class="flex justify-between text-xs text-ink/60"><dt>Includes GST</dt><dd>{{ cart.gstIncluded() | currency: 'SGD' : 'S$' }}</dd></div>
            </dl>

            @if (cart.shortOfMinimum() > 0) {
              <p class="rounded-lg bg-amber-50 p-3 text-sm text-amber-900">
                Add {{ cart.shortOfMinimum() | currency: 'SGD' : 'S$' }} more to reach the
                {{ store.info()?.minimumDeliveryOrder | currency: 'SGD' : 'S$' }} delivery minimum.
              </p>
            } @else if (cart.shortOfFreeDelivery(); as gap) {
              <p class="rounded-lg bg-brand-50 p-3 text-sm text-brand-800">Add {{ gap | currency: 'SGD' : 'S$' }} more for free delivery.</p>
            }

            @if (store.info(); as info) {
              @if (!info.isOpenNow || !info.isAcceptingOrders) {
                <p class="rounded-lg bg-red-50 p-3 text-sm text-red-800">We're closed right now. You can still build your cart.</p>
              }
            }

            <button type="button" disabled
              class="w-full cursor-not-allowed rounded-full bg-brand-500 py-3 font-semibold text-white opacity-50">
              Checkout
            </button>
            <p class="text-center text-xs text-ink/60">Online checkout is coming soon. Final prices are confirmed at checkout.</p>
            <button type="button" class="w-full text-sm text-ink/60 hover:underline" (click)="cart.clear()">Empty cart</button>
          </aside>
        </div>
      }
    </div>
  `,
})
export class CartPage {
  protected readonly cart = inject(CartService);
  protected readonly store = inject(StoreInfoService);
}
