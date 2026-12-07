import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Quote } from '../../core/api/checkout-api';

/** Totals and blocking issues from a server quote. Shared by the cart and checkout pages. */
@Component({
  selector: 'app-order-summary',
  imports: [CurrencyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let q = quote();
    <div [class.opacity-60]="updating()" aria-live="polite">
      <dl class="space-y-2 text-sm">
        <div class="flex justify-between"><dt>Subtotal</dt><dd>{{ q.subtotal | currency: 'SGD' : 'S$' }}</dd></div>
        @if (q.orderType === 'Delivery') {
          <div class="flex justify-between">
            <dt>Delivery fee</dt>
            <dd>{{ q.deliveryFee === 0 ? 'Free' : (q.deliveryFee | currency: 'SGD' : 'S$') }}</dd>
          </div>
        }
        <div class="flex justify-between border-t border-brand-100 pt-2 text-base font-bold">
          <dt>Total</dt><dd>{{ q.total | currency: 'SGD' : 'S$' }}</dd>
        </div>
        <div class="flex justify-between text-xs text-ink/60"><dt>Includes GST</dt><dd>{{ q.gstAmount | currency: 'SGD' : 'S$' }}</dd></div>
      </dl>

      <p class="mt-3 text-xs text-ink/60">
        {{ q.orderType === 'Delivery' ? 'Delivery in about ' : 'Ready for pickup in about ' }}{{ q.estimatedMinutes }} min.
      </p>

      @if (q.issues.length) {
        <ul class="mt-3 space-y-2">
          @for (issue of q.issues; track $index) {
            <li class="rounded-lg bg-amber-50 p-3 text-sm text-amber-900" role="alert">{{ issue }}</li>
          }
        </ul>
      } @else if (q.amountToFreeDelivery) {
        <p class="mt-3 rounded-lg bg-brand-50 p-3 text-sm text-brand-800">Add {{ q.amountToFreeDelivery | currency: 'SGD' : 'S$' }} more for free delivery.</p>
      }
    </div>
  `,
})
export class OrderSummary {
  readonly quote = input.required<Quote>();
  readonly updating = input(false);
}
