import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MenuItemSummary } from '../core/api/api.models';
import { CartService } from '../core/cart/cart';
import { DietBadges } from './diet-badges';

@Component({
  selector: 'app-dish-card',
  imports: [RouterLink, CurrencyPipe, DietBadges],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let d = dish();
    <article class="flex h-full flex-col overflow-hidden rounded-2xl border border-brand-100 bg-white shadow-sm transition hover:shadow-md"
      [class.opacity-60]="!d.isAvailable">
      <a [routerLink]="['/menu', d.slug]" class="block">
        @if (d.imageUrl) {
          <img [src]="d.imageUrl" [alt]="d.name" class="h-40 w-full object-cover" loading="lazy" />
        } @else {
          <div class="grid h-40 place-items-center bg-gradient-to-br from-brand-50 to-brand-100 text-5xl" aria-hidden="true">🍛</div>
        }
      </a>
      <div class="flex flex-1 flex-col gap-2 p-4">
        <div class="flex items-start justify-between gap-2">
          <h3 class="font-display font-semibold leading-snug">
            <a [routerLink]="['/menu', d.slug]" class="hover:text-brand-600">{{ d.name }}</a>
          </h3>
          <span class="shrink-0 font-semibold text-brand-700">{{ d.price | currency: 'SGD' : 'S$' }}</span>
        </div>
        <app-diet-badges [vegetarian]="d.isVegetarian" [vegan]="d.isVegan" [spice]="d.spiceLevel" />
        @if (d.description) {
          <p class="line-clamp-2 text-sm text-ink/70">{{ d.description }}</p>
        }
        <div class="mt-auto pt-2">
          @if (!d.isAvailable) {
            <span class="text-sm font-medium text-ink/60">Sold out</span>
          } @else if (d.hasOptions) {
            <a [routerLink]="['/menu', d.slug]"
              class="inline-block rounded-full border-2 border-brand-500 px-4 py-1.5 text-sm font-semibold text-brand-700 hover:bg-brand-50">
              Choose options
            </a>
          } @else {
            <button type="button" (click)="quickAdd()"
              class="rounded-full bg-brand-500 px-4 py-1.5 text-sm font-semibold text-white hover:bg-brand-600">
              {{ added() ? 'Added ✓' : 'Add to cart' }}
            </button>
          }
        </div>
      </div>
    </article>
  `,
})
export class DishCard {
  readonly dish = input.required<MenuItemSummary>();
  private readonly cart = inject(CartService);
  protected readonly added = signal(false);

  protected quickAdd(): void {
    const d = this.dish();
    this.cart.add({ kind: 'item', slug: d.slug, name: d.name, unitPrice: d.price, details: [], selections: [] });
    this.added.set(true);
    setTimeout(() => this.added.set(false), 1200);
  }
}
