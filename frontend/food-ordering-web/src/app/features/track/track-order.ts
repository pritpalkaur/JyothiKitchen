import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StoreInfoService } from '../../core/store/store-info';

/**
 * Order lookup form. The orders API (README Phase 7) does not exist yet, so a lookup
 * shows a clear "not available yet" message instead of pretending to find an order.
 * TODO(Phase 7): call GET /api/v1/orders/{orderNumber}?phone=… and show status history.
 */
@Component({
  selector: 'app-track-order',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-lg px-4 py-12">
      <h1 class="font-display text-3xl font-bold">Track your order</h1>
      <p class="mt-1 text-ink/70">Enter the order number from your confirmation and the phone number you ordered with.</p>

      <form class="mt-6 space-y-4 rounded-2xl bg-white p-6 ring-1 ring-brand-100" (submit)="$event.preventDefault(); submitted.set(true)">
        <label class="block text-sm font-medium">
          Order number
          <input name="orderNumber" required placeholder="e.g. JK-1042"
            class="mt-1 w-full rounded-lg bg-cream px-3 py-2 ring-1 ring-brand-200 outline-none focus:ring-brand-500" />
        </label>
        <label class="block text-sm font-medium">
          Phone number
          <input name="phone" type="tel" required placeholder="9123 4567" inputmode="tel"
            class="mt-1 w-full rounded-lg bg-cream px-3 py-2 ring-1 ring-brand-200 outline-none focus:ring-brand-500" />
        </label>
        <button type="submit" class="w-full rounded-full bg-brand-500 py-3 font-semibold text-white hover:bg-brand-600">Track order</button>
      </form>

      @if (submitted()) {
        <div class="mt-6 rounded-2xl bg-amber-50 p-5 text-sm text-amber-900" role="status">
          Online order tracking isn't available yet.
          @if (store.info(); as info) {
            For an update, please call us on <a class="font-semibold underline" [href]="'tel:' + info.phoneNumber">{{ info.phoneNumber }}</a>.
          }
        </div>
      }

      <p class="mt-8 text-center text-sm"><a routerLink="/menu" class="font-medium text-brand-700 hover:underline">← Back to menu</a></p>
    </div>
  `,
})
export class TrackOrder {
  protected readonly store = inject(StoreInfoService);
  protected readonly submitted = signal(false);
}
