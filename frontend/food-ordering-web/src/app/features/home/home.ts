import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { OrderType } from '../../core/api/api.models';
import { dealsResource, describeError, menuResource } from '../../core/api/catalogue-api';
import { CartService } from '../../core/cart/cart';
import { StoreInfoService } from '../../core/store/store-info';
import { DishCard } from '../../shared/dish-card';
import { LoadState } from '../../shared/load-state';

@Component({
  selector: 'app-home',
  imports: [RouterLink, CurrencyPipe, DishCard, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="bg-gradient-to-br from-brand-50 to-brand-100">
      <div class="mx-auto max-w-7xl px-4 py-20 text-center">
        @if (store.info(); as info) {
          <span class="inline-flex items-center gap-2 rounded-full bg-white px-3 py-1 text-sm font-medium ring-1 ring-brand-200">
            <span class="h-2 w-2 rounded-full" [class]="info.isOpenNow && info.isAcceptingOrders ? 'bg-green-500' : 'bg-red-500'"></span>
            {{ info.isOpenNow && info.isAcceptingOrders ? 'Open now' : 'Closed now' }}
          </span>
        }
        <h1 class="mt-4 font-display text-4xl font-bold md:text-5xl">Freshly made at <span class="text-brand-600">Jyothi Kitchen</span></h1>
        <p class="mx-auto mt-4 max-w-xl text-lg text-ink/70">Order online for delivery or self-pickup anywhere in Singapore.</p>
        <div class="mt-8 flex justify-center gap-3">
          <button type="button" (click)="start('Delivery')" class="rounded-full bg-brand-500 px-6 py-3 font-semibold text-white hover:bg-brand-600">Delivery</button>
          <button type="button" (click)="start('Pickup')" class="rounded-full border-2 border-brand-500 px-6 py-3 font-semibold text-brand-700 hover:bg-brand-50">Self-Pickup</button>
        </div>
        @if (store.info(); as info) {
          <p class="mt-4 text-sm text-ink/60">
            Delivery {{ info.deliveryFee | currency: 'SGD' : 'S$' }}
            @if (info.freeDeliveryThreshold !== null) { · free from {{ info.freeDeliveryThreshold | currency: 'SGD' : 'S$' }} }
            · minimum {{ info.minimumDeliveryOrder | currency: 'SGD' : 'S$' }}
          </p>
        }
      </div>
    </section>

    <section class="mx-auto max-w-7xl px-4 py-12">
      <div class="flex items-end justify-between">
        <h2 class="font-display text-2xl font-bold">Customer favourites</h2>
        <a routerLink="/menu" class="text-sm font-medium text-brand-700 hover:underline">Full menu →</a>
      </div>
      <div class="mt-6">
        <app-load-state [loading]="featured.isLoading()" [error]="featured.error() ? errorText(featured.error()) : null" (retry)="featured.reload()" />
        @if (featured.hasValue() && !featured.isLoading()) {
          <div class="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            @for (dish of featured.value().slice(0, 8); track dish.id) {
              <app-dish-card [dish]="dish" />
            }
          </div>
        }
      </div>
    </section>

    @if (deals.hasValue() && deals.value().length) {
      <section class="bg-white">
        <div class="mx-auto max-w-7xl px-4 py-12">
          <div class="flex items-end justify-between">
            <h2 class="font-display text-2xl font-bold">Deals &amp; combos</h2>
            <a routerLink="/deals" class="text-sm font-medium text-brand-700 hover:underline">All deals →</a>
          </div>
          <div class="mt-6 grid gap-5 md:grid-cols-2 lg:grid-cols-4">
            @for (deal of deals.value(); track deal.id) {
              <a [routerLink]="['/deals', deal.slug]" class="rounded-2xl bg-brand-50 p-5 ring-1 ring-brand-100 transition hover:shadow-md">
                <h3 class="font-display font-semibold">{{ deal.name }}</h3>
                <p class="mt-1 line-clamp-2 text-sm text-ink/70">{{ deal.description }}</p>
                <p class="mt-3 font-bold text-brand-700">{{ deal.price | currency: 'SGD' : 'S$' }}</p>
              </a>
            }
          </div>
        </div>
      </section>
    }
  `,
})
export class Home {
  private readonly cart = inject(CartService);
  private readonly router = inject(Router);
  protected readonly store = inject(StoreInfoService);

  protected readonly featured = menuResource(signal({ featured: true }));
  protected readonly deals = dealsResource();
  protected readonly errorText = describeError;

  protected start(type: OrderType): void {
    this.cart.orderType.set(type);
    void this.router.navigate(['/menu']);
  }
}
