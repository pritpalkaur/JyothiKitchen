import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, numberAttribute, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { describeError } from '../../../core/api/catalogue-api';
import { DietBadges } from '../../../shared/diet-badges';
import { LoadState } from '../../../shared/load-state';
import { AdminApi, adminCategoriesResource, AdminMenuItem, adminMenuResource } from '../admin-api';

@Component({
  selector: 'app-admin-menu',
  imports: [RouterLink, CurrencyPipe, DietBadges, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 class="font-display text-2xl font-bold">Dishes</h1>
        @if (items.hasValue()) { <p class="text-sm text-ink/60">{{ items.value().length }} dishes</p> }
      </div>
      <a routerLink="/admin/menu/new" class="rounded-full bg-brand-500 px-5 py-2 text-sm font-semibold text-white hover:bg-brand-600">+ Add dish</a>
    </div>

    <form class="mt-4 flex flex-wrap items-end gap-3 rounded-xl bg-white p-3 ring-1 ring-gray-200" (submit)="$event.preventDefault(); set({ search: q.value.trim() || null })">
      <label class="flex-1 text-xs font-medium text-ink/70">
        Search
        <input #q type="search" [value]="search() ?? ''" placeholder="Dish name" maxlength="100"
          class="mt-1 block w-full min-w-48 rounded-lg px-3 py-1.5 text-sm ring-1 ring-gray-300 outline-none focus:ring-2 focus:ring-brand-500" />
      </label>
      <label class="text-xs font-medium text-ink/70">
        Category
        <select (change)="set({ categoryId: $any($event.target).value || null })" class="mt-1 block rounded-lg px-2 py-1.5 text-sm ring-1 ring-gray-300">
          <option value="" [selected]="!categoryId()">All categories</option>
          @for (c of categories.value() ?? []; track c.id) {
            <option [value]="c.id" [selected]="categoryId() === c.id">{{ c.name }}{{ c.isActive ? '' : ' (hidden)' }}</option>
          }
        </select>
      </label>
      <button type="submit" class="rounded-lg bg-brand-500 px-4 py-1.5 text-sm font-semibold text-white hover:bg-brand-600">Search</button>
    </form>

    @if (actionError()) {
      <p class="mt-3 rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ actionError() }}</p>
    }

    <section class="mt-4">
      <app-load-state [loading]="items.isLoading() && !items.hasValue()" [error]="items.error() ? errorText(items.error()) : null" (retry)="items.reload()" />
      @if (items.hasValue()) {
        @if (items.value().length === 0) {
          <p class="rounded-xl bg-white py-16 text-center text-ink/60 ring-1 ring-gray-200">No dishes found.</p>
        } @else {
          <div class="overflow-x-auto rounded-xl bg-white ring-1 ring-gray-200">
            <table class="w-full text-left text-sm">
              <thead class="border-b border-gray-200 bg-gray-50 text-xs uppercase tracking-wide text-ink/60">
                <tr>
                  <th class="px-4 py-3">Dish</th>
                  <th class="px-4 py-3">Category</th>
                  <th class="px-4 py-3 text-right">Price</th>
                  <th class="px-4 py-3">Available</th>
                  <th class="px-4 py-3"><span class="sr-only">Actions</span></th>
                </tr>
              </thead>
              <tbody class="divide-y divide-gray-100">
                @for (d of items.value(); track d.id) {
                  <tr>
                    <td class="px-4 py-2">
                      <div class="flex items-center gap-3">
                        @if (d.imageUrl) {
                          <img [src]="d.imageUrl" alt="" class="h-12 w-12 shrink-0 rounded-lg object-cover" loading="lazy" />
                        } @else {
                          <span class="grid h-12 w-12 shrink-0 place-items-center rounded-lg bg-brand-50 text-xl" aria-hidden="true">🍛</span>
                        }
                        <div>
                          <a [routerLink]="['/admin/menu', d.id]" class="font-semibold hover:text-brand-700">{{ d.name }}</a>
                          @if (d.isFeatured) { <span class="ml-1 text-xs text-brand-700">★ Featured</span> }
                          <div><app-diet-badges [vegetarian]="d.isVegetarian" [vegan]="d.isVegan" [spice]="d.spiceLevel" /></div>
                        </div>
                      </div>
                    </td>
                    <td class="px-4 py-2">{{ d.categoryName }}</td>
                    <td class="px-4 py-2 text-right font-medium">{{ d.price | currency: 'SGD' : 'S$' }}</td>
                    <td class="px-4 py-2">
                      <button type="button" role="switch" [attr.aria-checked]="d.isAvailable" [disabled]="busyId() === d.id"
                        [attr.aria-label]="(d.isAvailable ? 'Mark sold out: ' : 'Mark available: ') + d.name"
                        (click)="toggle(d)" class="relative inline-flex h-6 w-11 items-center rounded-full transition disabled:opacity-50"
                        [class]="d.isAvailable ? 'bg-green-500' : 'bg-gray-300'">
                        <span class="inline-block h-5 w-5 rounded-full bg-white shadow transition" [class]="d.isAvailable ? 'translate-x-5' : 'translate-x-0.5'"></span>
                      </button>
                      <span class="ml-2 text-xs text-ink/60">{{ d.isAvailable ? 'On menu' : 'Sold out' }}</span>
                    </td>
                    <td class="px-4 py-2 text-right">
                      <a [routerLink]="['/admin/menu', d.id]" class="rounded-lg px-3 py-1.5 text-sm font-medium text-brand-700 ring-1 ring-brand-200 hover:bg-brand-50">Edit</a>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      }
    </section>
  `,
})
export class AdminMenu {
  private readonly api = inject(AdminApi);
  private readonly router = inject(Router);

  readonly search = input<string>(); // query params
  readonly categoryId = input(undefined, { transform: (v: unknown) => (v ? numberAttribute(v) : undefined) });

  protected readonly categories = adminCategoriesResource();
  protected readonly items = adminMenuResource(computed(() => ({ search: this.search(), categoryId: this.categoryId() })));
  protected readonly busyId = signal<number | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly errorText = describeError;

  protected set(change: Record<string, string | null>): void {
    void this.router.navigate([], { queryParams: change, queryParamsHandling: 'merge' });
  }

  protected async toggle(d: AdminMenuItem): Promise<void> {
    this.busyId.set(d.id);
    this.actionError.set(null);
    try {
      const updated = await firstValueFrom(this.api.setAvailability(d.id, !d.isAvailable));
      this.items.update((list) => list?.map((x) => (x.id === updated.id ? updated : x)));
    } catch (e) {
      this.actionError.set(`Could not update ${d.name}: ${describeError(e)}`);
    } finally {
      this.busyId.set(null);
    }
  }
}
