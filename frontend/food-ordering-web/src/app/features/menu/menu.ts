import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MenuFilters, SpiceLevel } from '../../core/api/api.models';
import { categoriesResource, describeError, menuResource } from '../../core/api/catalogue-api';
import { DishCard } from '../../shared/dish-card';
import { LoadState } from '../../shared/load-state';

const SPICE_LEVELS: SpiceLevel[] = ['None', 'Mild', 'Medium', 'Hot'];

@Component({
  selector: 'app-menu',
  imports: [RouterLink, DishCard, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-7xl px-4 py-8">
      <h1 class="font-display text-3xl font-bold">Our Menu</h1>
      <p class="mt-1 text-ink/70">All prices in SGD, inclusive of GST.</p>

      <!-- Categories -->
      <nav class="-mx-4 mt-6 flex gap-2 overflow-x-auto px-4 pb-2" aria-label="Menu categories">
        <a routerLink="/menu" [queryParams]="{ category: null }" queryParamsHandling="merge"
          class="shrink-0 rounded-full px-4 py-2 text-sm font-medium"
          [class]="!category() ? 'bg-brand-500 text-white' : 'bg-white text-ink ring-1 ring-brand-200 hover:bg-brand-50'">
          All
        </a>
        @for (c of categories.value() ?? []; track c.id) {
          <a routerLink="/menu" [queryParams]="{ category: c.slug }" queryParamsHandling="merge"
            class="shrink-0 rounded-full px-4 py-2 text-sm font-medium"
            [class]="category() === c.slug ? 'bg-brand-500 text-white' : 'bg-white text-ink ring-1 ring-brand-200 hover:bg-brand-50'">
            {{ c.name }} <span class="opacity-70">({{ c.itemCount }})</span>
          </a>
        }
      </nav>

      <!-- Filters -->
      <form class="mt-4 flex flex-wrap items-center gap-3 rounded-2xl bg-white p-4 ring-1 ring-brand-100" (submit)="$event.preventDefault()">
        <label class="flex min-w-48 flex-1 items-center gap-2 rounded-full bg-cream px-4 py-2 ring-1 ring-brand-200 focus-within:ring-brand-500">
          <span aria-hidden="true">🔍</span>
          <span class="sr-only">Search dishes</span>
          <input #q type="search" placeholder="Search dishes…" maxlength="50" [value]="search() ?? ''"
            (keyup.enter)="setFilter('search', q.value.trim() || null)" (search)="setFilter('search', q.value.trim() || null)"
            class="w-full bg-transparent text-sm outline-none" />
        </label>
        <label class="flex items-center gap-2 text-sm">
          <input type="checkbox" class="accent-brand-500" [checked]="veg()" (change)="setFilter('veg', veg() ? null : 'true')" />
          Vegetarian only
        </label>
        <label class="flex items-center gap-2 text-sm">
          Max spice
          <select class="rounded-lg bg-cream px-2 py-1 ring-1 ring-brand-200" (change)="setFilter('spice', $any($event.target).value || null)">
            <option value="" [selected]="!spice()">Any</option>
            @for (s of spiceLevels; track s) {
              <option [value]="s" [selected]="spice() === s">{{ s === 'None' ? 'Not spicy' : s }}</option>
            }
          </select>
        </label>
        @if (hasFilters()) {
          <a routerLink="/menu" [queryParams]="{ category: category() ?? null }" class="text-sm font-medium text-brand-700 hover:underline">Clear filters</a>
        }
      </form>

      <!-- Dishes -->
      <section class="mt-6" aria-live="polite">
        <app-load-state [loading]="menu.isLoading()" [error]="menu.error() ? errorText(menu.error()) : null" (retry)="menu.reload()" />
        @if (menu.hasValue() && !menu.isLoading()) {
          @if (menu.value().length === 0) {
            <p class="py-16 text-center text-ink/60">No dishes match your filters.</p>
          } @else {
            <div class="grid gap-5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
              @for (dish of menu.value(); track dish.id) {
                <app-dish-card [dish]="dish" />
              }
            </div>
          }
        }
      </section>
    </div>
  `,
})
export class Menu {
  private readonly router = inject(Router);

  // Bound from query params (withComponentInputBinding).
  readonly category = input<string>();
  readonly search = input<string>();
  readonly veg = input(false, { transform: (v: unknown) => v === true || v === 'true' });
  readonly spice = input<SpiceLevel | undefined, unknown>(undefined, {
    transform: (v: unknown) => (SPICE_LEVELS.includes(v as SpiceLevel) ? (v as SpiceLevel) : undefined),
  });

  protected readonly spiceLevels = SPICE_LEVELS;
  protected readonly filters = computed<MenuFilters>(() => ({
    category: this.category(),
    search: this.search(),
    vegetarian: this.veg() || undefined,
    maxSpice: this.spice(),
  }));
  protected readonly hasFilters = computed(() => !!(this.search() || this.veg() || this.spice()));

  protected readonly categories = categoriesResource();
  protected readonly menu = menuResource(this.filters);
  protected readonly errorText = describeError;

  protected setFilter(name: 'search' | 'veg' | 'spice', value: string | null): void {
    void this.router.navigate(['/menu'], { queryParams: { [name]: value }, queryParamsHandling: 'merge' });
  }
}
