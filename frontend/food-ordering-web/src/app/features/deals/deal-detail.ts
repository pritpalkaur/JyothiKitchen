import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { dealResource, describeError } from '../../core/api/catalogue-api';
import { CartService } from '../../core/cart/cart';
import { LoadState } from '../../shared/load-state';

@Component({
  selector: 'app-deal-detail',
  imports: [RouterLink, CurrencyPipe, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-3xl px-4 py-8">
      <a routerLink="/deals" class="text-sm font-medium text-brand-700 hover:underline">← All deals</a>

      <app-load-state [loading]="deal.isLoading()" [error]="deal.error() ? errorText(deal.error()) : null" (retry)="deal.reload()" />

      @if (deal.hasValue() && !deal.isLoading()) {
        @let d = deal.value();
        <h1 class="mt-4 font-display text-3xl font-bold">{{ d.name }}</h1>
        @if (d.description) {
          <p class="mt-2 text-ink/70">{{ d.description }}</p>
        }
        <p class="mt-2 text-xl font-semibold text-brand-700">{{ d.price | currency: 'SGD' : 'S$' }}</p>

        <form class="mt-6 space-y-5" (submit)="$event.preventDefault(); addToCart()">
          @for (slot of d.slots; track slot.id) {
            <fieldset class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
              <legend class="px-1 font-display font-semibold">{{ slot.name }}</legend>
              <div [class]="slot.quantity > 1 ? 'grid gap-3 sm:grid-cols-2' : 'grid gap-3'">
                @for (pick of picks()[slot.id]; track $index) {
                  <label class="block text-sm">
                    @if (slot.quantity > 1) { <span class="mb-1 block text-ink/60">Choice {{ $index + 1 }}</span> }
                    <select class="w-full rounded-lg bg-cream px-3 py-2 ring-1 ring-brand-200 focus:ring-brand-500"
                      [class.ring-red-400]="showErrors() && !pick"
                      (change)="choose(slot.id, $index, +$any($event.target).value)">
                      <option value="0" [selected]="!pick">Select…</option>
                      @for (item of slot.eligibleItems; track item.id) {
                        <option [value]="item.id" [disabled]="!item.isAvailable" [selected]="pick === item.id">
                          {{ item.name }}{{ item.isVegetarian ? ' (V)' : '' }}{{ item.isAvailable ? '' : ' (sold out)' }}
                        </option>
                      }
                    </select>
                  </label>
                }
              </div>
            </fieldset>
          }

          @if (showErrors() && !complete()) {
            <p class="text-sm text-red-700" role="alert">Please make a choice for every slot.</p>
          }
          <p class="text-xs text-ink/60">Dishes in deals come with their default spice level and portion.</p>

          <button type="submit" [disabled]="!d.slots.length"
            class="rounded-full bg-brand-500 px-6 py-3 font-semibold text-white hover:bg-brand-600 disabled:opacity-50">
            Add deal to cart · {{ d.price | currency: 'SGD' : 'S$' }}
          </button>
        </form>
      }
    </div>
  `,
})
export class DealDetail {
  private readonly cart = inject(CartService);
  private readonly router = inject(Router);

  readonly slug = input<string>(); // route param
  protected readonly deal = dealResource(this.slug);
  protected readonly errorText = describeError;
  protected readonly showErrors = signal(false);

  /** slotId -> chosen dish id per position (0 = not chosen). */
  protected readonly picks = linkedSignal<Record<number, number[]>>(() => {
    const slots = this.deal.hasValue() ? this.deal.value().slots : [];
    return Object.fromEntries(slots.map((s) => [s.id, Array<number>(s.quantity).fill(0)]));
  });

  protected readonly complete = computed(() => Object.values(this.picks()).every((p) => p.every((id) => id > 0)));

  protected choose(slotId: number, index: number, itemId: number): void {
    this.picks.update((p) => ({ ...p, [slotId]: p[slotId].map((v, i) => (i === index ? itemId : v)) }));
  }

  protected addToCart(): void {
    if (!this.deal.hasValue()) return;
    if (!this.complete()) {
      this.showErrors.set(true);
      return;
    }
    const d = this.deal.value();
    const picks = this.picks();
    const details = d.slots.map((s) => {
      const names = picks[s.id].map((id) => s.eligibleItems.find((i) => i.id === id)?.name ?? '?');
      return `${s.name}: ${names.join(', ')}`;
    });
    // Slot order matters for a deal, so keep selections in slot order (not sorted by the cart key).
    const selections = d.slots.flatMap((s) => picks[s.id]);
    this.cart.add({ kind: 'deal', slug: d.slug, name: d.name, unitPrice: d.price, details, selections });
    void this.router.navigate(['/cart']);
  }
}
