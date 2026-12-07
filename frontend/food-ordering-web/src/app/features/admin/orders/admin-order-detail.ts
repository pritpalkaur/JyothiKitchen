import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, numberAttribute } from '@angular/core';
import { RouterLink } from '@angular/router';
import { describeError } from '../../../core/api/catalogue-api';
import { LoadState } from '../../../shared/load-state';
import { adminOrderResource, humanise, STATUS_STYLES } from '../admin-api';

@Component({
  selector: 'app-admin-order-detail',
  imports: [RouterLink, CurrencyPipe, DatePipe, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a routerLink="/admin/orders" class="text-sm font-medium text-brand-700 hover:underline">← All orders</a>

    <app-load-state [loading]="order.isLoading()" [error]="order.error() ? errorText(order.error()) : null" (retry)="order.reload()" />

    @if (order.hasValue() && !order.isLoading()) {
      @let o = order.value();
      <div class="mt-3 flex flex-wrap items-center gap-3">
        <h1 class="font-display text-2xl font-bold">Order {{ o.orderNumber }}</h1>
        <span class="rounded-full px-2.5 py-0.5 text-sm font-semibold" [class]="statusStyle[o.status]">{{ humanise(o.status) }}</span>
      </div>
      <p class="text-sm text-ink/60">
        Placed {{ o.placedAtUtc | date: 'EEE d MMM y, h:mm a' : '+0800' }}
        @if (o.scheduledForUtc) { · Scheduled for {{ o.scheduledForUtc | date: 'EEE d MMM, h:mm a' : '+0800' }} } @else { · ASAP }
      </p>

      <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_20rem]">
        <!-- Items -->
        <section class="rounded-xl bg-white ring-1 ring-gray-200">
          <h2 class="border-b border-gray-100 px-5 py-3 font-semibold">Items</h2>
          <ul class="divide-y divide-gray-100">
            @for (item of o.items; track $index) {
              <li class="flex gap-4 px-5 py-3">
                <span class="w-8 shrink-0 font-semibold">{{ item.quantity }}×</span>
                <div class="min-w-0 flex-1">
                  <p class="font-medium">
                    {{ item.name }}
                    @if (item.isDeal) { <span class="ml-1 rounded-full bg-brand-100 px-2 py-0.5 text-xs text-brand-800">Deal</span> }
                  </p>
                  @for (opt of item.options; track $index) {
                    <p class="text-sm text-ink/60">
                      {{ opt.groupName }}: {{ opt.choiceName }}
                      @if (opt.priceAdjustment !== 0) { ({{ opt.priceAdjustment > 0 ? '+' : '' }}{{ opt.priceAdjustment | currency: 'SGD' : 'S$' }}) }
                    </p>
                  }
                  @if (item.notes) { <p class="text-sm italic text-ink/60">“{{ item.notes }}”</p> }
                </div>
                <div class="text-right text-sm">
                  <p class="font-semibold">{{ item.lineTotal | currency: 'SGD' : 'S$' }}</p>
                  <p class="text-ink/50">{{ item.unitPrice | currency: 'SGD' : 'S$' }} each</p>
                </div>
              </li>
            }
          </ul>
          <dl class="space-y-1 border-t border-gray-100 px-5 py-4 text-sm">
            <div class="flex justify-between"><dt>Subtotal</dt><dd>{{ o.subtotal | currency: 'SGD' : 'S$' }}</dd></div>
            @if (o.orderType === 'Delivery') {
              <div class="flex justify-between"><dt>Delivery fee</dt><dd>{{ o.deliveryFee === 0 ? 'Free' : (o.deliveryFee | currency: 'SGD' : 'S$') }}</dd></div>
            }
            @if (o.discount > 0) {
              <div class="flex justify-between text-green-700"><dt>Discount</dt><dd>−{{ o.discount | currency: 'SGD' : 'S$' }}</dd></div>
            }
            <div class="flex justify-between pt-1 text-base font-bold"><dt>Total</dt><dd>{{ o.total | currency: 'SGD' : 'S$' }}</dd></div>
            <div class="flex justify-between text-xs text-ink/50"><dt>Includes GST</dt><dd>{{ o.gstAmount | currency: 'SGD' : 'S$' }}</dd></div>
          </dl>
          @if (o.notes) {
            <p class="border-t border-gray-100 px-5 py-3 text-sm"><span class="font-medium">Order note:</span> {{ o.notes }}</p>
          }
        </section>

        <div class="space-y-6">
          <section class="rounded-xl bg-white p-5 text-sm ring-1 ring-gray-200">
            <h2 class="font-semibold">Customer</h2>
            <p class="mt-2">{{ o.customerName }}</p>
            <p><a [href]="'tel:' + o.customerPhone" class="text-brand-700 hover:underline">{{ o.customerPhone }}</a></p>
            @if (o.customerEmail) { <p><a [href]="'mailto:' + o.customerEmail" class="text-brand-700 hover:underline">{{ o.customerEmail }}</a></p> }

            <h2 class="mt-4 font-semibold">{{ o.orderType === 'Pickup' ? 'Self-pickup' : 'Delivery address' }}</h2>
            @if (o.deliveryAddress; as a) {
              <p class="mt-2">{{ a.addressLine }}</p>
              @if (a.unitNumber || a.buildingName) { <p>{{ a.unitNumber }} {{ a.buildingName }}</p> }
              <p>Singapore {{ a.postalCode }}</p>
            } @else {
              <p class="mt-2 text-ink/60">Customer collects from the store.</p>
            }

            <h2 class="mt-4 font-semibold">Payment</h2>
            <p class="mt-2">{{ humanise(o.paymentMethod) }} · {{ o.paymentStatus }}</p>
          </section>

          <section class="rounded-xl bg-white p-5 text-sm ring-1 ring-gray-200">
            <h2 class="font-semibold">Timeline</h2>
            <ol class="mt-3 space-y-3 border-l-2 border-brand-200 pl-4">
              @for (h of o.statusHistory; track $index) {
                <li>
                  <p class="font-medium">{{ humanise(h.status) }}</p>
                  <p class="text-xs text-ink/50">{{ h.changedAtUtc | date: 'd MMM, h:mm a' : '+0800' }}</p>
                  @if (h.note) { <p class="text-xs text-ink/70">{{ h.note }}</p> }
                </li>
              }
            </ol>
          </section>
        </div>
      </div>
    }
  `,
})
export class AdminOrderDetail {
  readonly id = input(undefined, { transform: numberAttribute }); // route param
  protected readonly order = adminOrderResource(this.id);
  protected readonly statusStyle = STATUS_STYLES;
  protected readonly humanise = humanise;
  protected readonly errorText = describeError;
}
