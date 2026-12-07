import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { describeError } from '../../core/api/catalogue-api';
import { OrderStatus, orderResource, statusLabel } from '../../core/api/checkout-api';
import { LoadState } from '../../shared/load-state';

const DELIVERY_STEPS: OrderStatus[] = ['Placed', 'Confirmed', 'Preparing', 'OutForDelivery', 'Completed'];
const PICKUP_STEPS: OrderStatus[] = ['Placed', 'Confirmed', 'Preparing', 'ReadyForPickup', 'Completed'];

@Component({
  selector: 'app-order-confirmation',
  imports: [RouterLink, CurrencyPipe, DatePipe, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-3xl px-4 py-8">
      <app-load-state [loading]="order.isLoading() && !order.hasValue()" [error]="order.error() ? errorText(order.error()) : null" (retry)="order.reload()" />

      @if (order.hasValue()) {
        @let o = order.value();
        <div class="rounded-2xl bg-white p-6 text-center ring-1 ring-brand-100">
          @if (o.status === 'Cancelled') {
            <p class="text-5xl" aria-hidden="true">✖️</p>
            <h1 class="mt-2 font-display text-2xl font-bold">Order cancelled</h1>
          } @else {
            <p class="text-5xl" aria-hidden="true">🎉</p>
            <h1 class="mt-2 font-display text-2xl font-bold">Thank you, {{ o.customerName }}!</h1>
            <p class="mt-1 text-ink/70">Your order has been received.</p>
          }
          <p class="mt-4 text-sm text-ink/60">Order number</p>
          <p class="font-display text-3xl font-bold tracking-wider text-brand-700">{{ o.orderNumber }}</p>
          @if (o.status !== 'Cancelled' && o.status !== 'Completed') {
            <p class="mt-3 text-sm">
              {{ o.orderType === 'Delivery' ? 'Estimated delivery' : 'Ready for pickup' }} around
              <span class="font-semibold">{{ o.estimatedReadyAtUtc | date: 'h:mm a' : '+0800' }}</span>
            </p>
          }
          <p class="mt-2 text-xs text-ink/50">Bookmark this page to check your order status.</p>
        </div>

        <!-- Progress -->
        @if (o.status !== 'Cancelled') {
          <ol class="mt-6 grid grid-cols-5 gap-1 text-center text-xs" aria-label="Order progress">
            @for (s of steps(); track s; let i = $index) {
              <li>
                <span class="mx-auto block h-2 rounded-full" [class]="i <= stepIndex() ? 'bg-brand-500' : 'bg-brand-100'"></span>
                <span class="mt-1 block" [class.font-semibold]="i === stepIndex()" [attr.aria-current]="i === stepIndex() ? 'step' : null">{{ label(s) }}</span>
              </li>
            }
          </ol>
          <div class="mt-2 text-right">
            <button type="button" (click)="order.reload()" class="text-sm text-brand-700 hover:underline" [disabled]="order.isLoading()">
              {{ order.isLoading() ? 'Checking…' : '↻ Refresh status' }}
            </button>
          </div>
        }

        <div class="mt-4 grid gap-6 md:grid-cols-2">
          <section class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
            <h2 class="font-semibold">Items</h2>
            <ul class="mt-3 space-y-3 text-sm">
              @for (item of o.items; track $index) {
                <li class="flex justify-between gap-3">
                  <div>
                    <p>{{ item.quantity }}× {{ item.name }}</p>
                    @for (d of item.details; track $index) { <p class="text-xs text-ink/60">{{ d }}</p> }
                  </div>
                  <span class="shrink-0">{{ item.lineTotal | currency: 'SGD' : 'S$' }}</span>
                </li>
              }
            </ul>
            <dl class="mt-4 space-y-1 border-t border-brand-100 pt-3 text-sm">
              <div class="flex justify-between"><dt>Subtotal</dt><dd>{{ o.subtotal | currency: 'SGD' : 'S$' }}</dd></div>
              @if (o.orderType === 'Delivery') {
                <div class="flex justify-between"><dt>Delivery fee</dt><dd>{{ o.deliveryFee === 0 ? 'Free' : (o.deliveryFee | currency: 'SGD' : 'S$') }}</dd></div>
              }
              <div class="flex justify-between text-base font-bold"><dt>Total</dt><dd>{{ o.total | currency: 'SGD' : 'S$' }}</dd></div>
              <div class="flex justify-between text-xs text-ink/50"><dt>Includes GST</dt><dd>{{ o.gstAmount | currency: 'SGD' : 'S$' }}</dd></div>
            </dl>
          </section>

          <section class="space-y-4 rounded-2xl bg-white p-5 text-sm ring-1 ring-brand-100">
            <div>
              <h2 class="font-semibold">{{ o.orderType === 'Delivery' ? 'Delivering to' : 'Self-pickup' }}</h2>
              @if (o.deliveryAddress; as a) {
                <p class="mt-1">{{ a.addressLine }}@if (a.unitNumber) {, {{ a.unitNumber }}}</p>
                @if (a.buildingName) { <p>{{ a.buildingName }}</p> }
                <p>Singapore {{ a.postalCode }}</p>
              } @else {
                <p class="mt-1">Collect from Jyothi Kitchen.</p>
              }
            </div>
            <div>
              <h2 class="font-semibold">Payment</h2>
              <p class="mt-1">{{ o.paymentMethod === 'CashOnDelivery' ? 'Cash on delivery' : 'Pay at counter' }} · {{ o.paymentStatus }}</p>
            </div>
            <div>
              <h2 class="font-semibold">Contact</h2>
              <p class="mt-1">{{ o.customerName }} · {{ o.maskedPhone }}</p>
            </div>
            @if (o.notes) {
              <div><h2 class="font-semibold">Your note</h2><p class="mt-1">{{ o.notes }}</p></div>
            }
            <p class="text-ink/60">Questions? Call us on <a class="font-semibold text-brand-700" [href]="'tel:' + o.storePhone">{{ o.storePhone }}</a>.</p>
          </section>
        </div>

        <p class="mt-8 text-center"><a routerLink="/menu" class="rounded-full bg-brand-500 px-6 py-2.5 font-semibold text-white hover:bg-brand-600">Order something else</a></p>
      }
    </div>
  `,
})
export class OrderConfirmation {
  readonly publicId = input<string>(); // route param
  protected readonly order = orderResource(this.publicId);
  protected readonly errorText = describeError;
  protected readonly label = statusLabel;

  protected readonly steps = computed(() =>
    this.order.hasValue() && this.order.value().orderType === 'Pickup' ? PICKUP_STEPS : DELIVERY_STEPS,
  );
  protected readonly stepIndex = computed(() => (this.order.hasValue() ? this.steps().indexOf(this.order.value().status) : 0));
}
