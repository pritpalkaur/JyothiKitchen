import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { dealsResource, describeError } from '../../core/api/catalogue-api';
import { LoadState } from '../../shared/load-state';

@Component({
  selector: 'app-deals',
  imports: [RouterLink, CurrencyPipe, DatePipe, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-7xl px-4 py-8">
      <h1 class="font-display text-3xl font-bold">Deals &amp; Combos</h1>
      <p class="mt-1 text-ink/70">Build your meal and save.</p>

      <app-load-state [loading]="deals.isLoading()" [error]="deals.error() ? errorText(deals.error()) : null" (retry)="deals.reload()" />

      @if (deals.hasValue() && !deals.isLoading()) {
        @if (deals.value().length === 0) {
          <p class="py-16 text-center text-ink/60">No deals right now. Check back soon!</p>
        } @else {
          <div class="mt-6 grid gap-6 md:grid-cols-2">
            @for (deal of deals.value(); track deal.id) {
              <article class="flex flex-col overflow-hidden rounded-2xl border border-brand-100 bg-white shadow-sm sm:flex-row">
                @if (deal.imageUrl) {
                  <img [src]="deal.imageUrl" [alt]="deal.name" class="h-44 w-full object-cover sm:h-auto sm:w-48" loading="lazy" />
                } @else {
                  <div class="grid h-44 place-items-center bg-gradient-to-br from-brand-100 to-brand-200 text-6xl sm:h-auto sm:w-48" aria-hidden="true">🎉</div>
                }
                <div class="flex flex-1 flex-col p-5">
                  <div class="flex items-start justify-between gap-3">
                    <h2 class="font-display text-xl font-semibold">{{ deal.name }}</h2>
                    <span class="shrink-0 text-lg font-bold text-brand-700">{{ deal.price | currency: 'SGD' : 'S$' }}</span>
                  </div>
                  @if (deal.description) {
                    <p class="mt-1 text-sm text-ink/70">{{ deal.description }}</p>
                  }
                  <ul class="mt-3 space-y-1 text-sm">
                    @for (inc of deal.includes; track $index) {
                      <li>✓ {{ inc }}</li>
                    }
                  </ul>
                  @if (deal.validToUtc) {
                    <p class="mt-2 text-xs text-ink/60">Ends {{ deal.validToUtc | date: 'd MMM y' }}</p>
                  }
                  <a [routerLink]="['/deals', deal.slug]"
                    class="mt-4 self-start rounded-full bg-brand-500 px-5 py-2 text-sm font-semibold text-white hover:bg-brand-600">
                    Build this deal
                  </a>
                </div>
              </article>
            }
          </div>
        }
      }
    </div>
  `,
})
export class Deals {
  protected readonly deals = dealsResource();
  protected readonly errorText = describeError;
}
