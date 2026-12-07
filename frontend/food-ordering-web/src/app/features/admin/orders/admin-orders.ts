import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { OrderType } from '../../../core/api/api.models';
import { describeError } from '../../../core/api/catalogue-api';
import { LoadState } from '../../../shared/load-state';
import { adminOrdersResource, humanise, ORDER_STATUSES, OrderFilters, OrderStatus, STATUS_STYLES } from '../admin-api';

const PAGE_SIZE = 20;

@Component({
  selector: 'app-admin-orders',
  imports: [RouterLink, CurrencyPipe, DatePipe, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 class="font-display text-2xl font-bold">Orders</h1>
        @if (orders.hasValue()) {
          <p class="text-sm text-ink/60">{{ orders.value().totalCount }} order{{ orders.value().totalCount === 1 ? '' : 's' }}</p>
        }
      </div>
      <button type="button" (click)="orders.reload()" class="rounded-lg bg-white px-3 py-1.5 text-sm ring-1 ring-gray-300 hover:bg-gray-50">↻ Refresh</button>
    </div>

    <!-- Status tabs -->
    <nav class="-mx-4 mt-4 flex gap-1 overflow-x-auto px-4" aria-label="Filter by status">
      <button type="button" (click)="set({ status: null })" class="shrink-0 rounded-full px-3 py-1.5 text-sm font-medium"
        [class]="!status() ? 'bg-ink text-white' : 'bg-white ring-1 ring-gray-300 hover:bg-gray-50'">All</button>
      @for (s of statuses; track s) {
        <button type="button" (click)="set({ status: s })" class="shrink-0 rounded-full px-3 py-1.5 text-sm font-medium"
          [class]="status() === s ? 'bg-ink text-white' : 'bg-white ring-1 ring-gray-300 hover:bg-gray-50'">{{ humanise(s) }}</button>
      }
    </nav>

    <!-- Filters -->
    <form class="mt-3 flex flex-wrap items-end gap-3 rounded-xl bg-white p-3 ring-1 ring-gray-200" (submit)="$event.preventDefault(); set({ search: q.value.trim() || null })">
      <label class="flex-1 text-xs font-medium text-ink/70">
        Search
        <input #q type="search" [value]="search() ?? ''" placeholder="Order no., name or phone" maxlength="100"
          class="mt-1 block w-full min-w-48 rounded-lg px-3 py-1.5 text-sm ring-1 ring-gray-300 outline-none focus:ring-2 focus:ring-brand-500" />
      </label>
      <label class="text-xs font-medium text-ink/70">
        Type
        <select (change)="set({ type: $any($event.target).value || null })" class="mt-1 block rounded-lg px-2 py-1.5 text-sm ring-1 ring-gray-300">
          <option value="" [selected]="!type()">All</option>
          <option value="Delivery" [selected]="type() === 'Delivery'">Delivery</option>
          <option value="Pickup" [selected]="type() === 'Pickup'">Pickup</option>
        </select>
      </label>
      <label class="text-xs font-medium text-ink/70">
        From
        <input type="date" [value]="from() ?? ''" (change)="set({ from: $any($event.target).value || null })"
          class="mt-1 block rounded-lg px-2 py-1 text-sm ring-1 ring-gray-300" />
      </label>
      <label class="text-xs font-medium text-ink/70">
        To
        <input type="date" [value]="to() ?? ''" (change)="set({ to: $any($event.target).value || null })"
          class="mt-1 block rounded-lg px-2 py-1 text-sm ring-1 ring-gray-300" />
      </label>
      <button type="submit" class="rounded-lg bg-brand-500 px-4 py-1.5 text-sm font-semibold text-white hover:bg-brand-600">Search</button>
      @if (hasFilters()) {
        <a routerLink="/admin/orders" class="py-1.5 text-sm text-brand-700 hover:underline">Clear</a>
      }
    </form>

    <section class="mt-4">
      <app-load-state [loading]="orders.isLoading() && !orders.hasValue()" [error]="orders.error() ? errorText(orders.error()) : null" (retry)="orders.reload()" />
      @if (orders.hasValue()) {
        @let page = orders.value();
        @if (page.items.length === 0) {
          <p class="rounded-xl bg-white py-16 text-center text-ink/60 ring-1 ring-gray-200">No orders match these filters.</p>
        } @else {
          <div class="overflow-x-auto rounded-xl bg-white ring-1 ring-gray-200" [class.opacity-60]="orders.isLoading()">
            <table class="w-full text-left text-sm">
              <thead class="border-b border-gray-200 bg-gray-50 text-xs uppercase tracking-wide text-ink/60">
                <tr>
                  <th class="px-4 py-3">Order</th>
                  <th class="px-4 py-3">Placed</th>
                  <th class="px-4 py-3">Customer</th>
                  <th class="px-4 py-3">Type</th>
                  <th class="px-4 py-3">Status</th>
                  <th class="px-4 py-3">Payment</th>
                  <th class="px-4 py-3 text-right">Total</th>
                </tr>
              </thead>
              <tbody class="divide-y divide-gray-100">
                @for (o of page.items; track o.id) {
                  <tr class="cursor-pointer hover:bg-brand-50/50" (click)="open(o.id)">
                    <td class="px-4 py-3 font-semibold">
                      <a [routerLink]="['/admin/orders', o.id]" class="hover:text-brand-700" (click)="$event.stopPropagation()">{{ o.orderNumber }}</a>
                      <span class="block text-xs font-normal text-ink/50">{{ o.itemCount }} item{{ o.itemCount === 1 ? '' : 's' }}</span>
                    </td>
                    <td class="px-4 py-3 whitespace-nowrap">{{ o.placedAtUtc | date: 'd MMM, h:mm a' : '+0800' }}</td>
                    <td class="px-4 py-3">{{ o.customerName }}<span class="block text-xs text-ink/50">{{ o.customerPhone }}</span></td>
                    <td class="px-4 py-3">{{ o.orderType === 'Pickup' ? 'Self-pickup' : 'Delivery' }}</td>
                    <td class="px-4 py-3"><span class="rounded-full px-2 py-0.5 text-xs font-semibold whitespace-nowrap" [class]="statusStyle[o.status]">{{ humanise(o.status) }}</span></td>
                    <td class="px-4 py-3 text-xs">{{ humanise(o.paymentMethod) }}<span class="block text-ink/50">{{ o.paymentStatus }}</span></td>
                    <td class="px-4 py-3 text-right font-semibold">{{ o.total | currency: 'SGD' : 'S$' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          @if (page.totalPages > 1) {
            <nav class="mt-4 flex items-center justify-between text-sm" aria-label="Pages">
              <button type="button" [disabled]="page.page <= 1" (click)="set({ page: page.page - 1 })"
                class="rounded-lg bg-white px-3 py-1.5 ring-1 ring-gray-300 disabled:opacity-40">← Newer</button>
              <span class="text-ink/60">Page {{ page.page }} of {{ page.totalPages }}</span>
              <button type="button" [disabled]="page.page >= page.totalPages" (click)="set({ page: page.page + 1 })"
                class="rounded-lg bg-white px-3 py-1.5 ring-1 ring-gray-300 disabled:opacity-40">Older →</button>
            </nav>
          }
        }
      }
    </section>
  `,
})
export class AdminOrders {
  private readonly router = inject(Router);

  // Query params (bookmarkable filters).
  readonly status = input<OrderStatus | undefined, unknown>(undefined, {
    transform: (v: unknown) => (ORDER_STATUSES.includes(v as OrderStatus) ? (v as OrderStatus) : undefined),
  });
  readonly type = input<OrderType | undefined, unknown>(undefined, {
    transform: (v: unknown) => (v === 'Delivery' || v === 'Pickup' ? v : undefined),
  });
  readonly search = input<string>();
  readonly from = input<string>();
  readonly to = input<string>();
  readonly page = input(1, { transform: (v: unknown) => Math.max(1, Number(v) || 1) });

  protected readonly statuses = ORDER_STATUSES;
  protected readonly statusStyle = STATUS_STYLES;
  protected readonly humanise = humanise;
  protected readonly errorText = describeError;

  protected readonly filters = computed<OrderFilters>(() => ({
    status: this.status(),
    orderType: this.type(),
    search: this.search(),
    from: this.from(),
    to: this.to(),
    page: this.page(),
    pageSize: PAGE_SIZE,
  }));
  protected readonly hasFilters = computed(() => !!(this.status() || this.type() || this.search() || this.from() || this.to()));
  protected readonly orders = adminOrdersResource(this.filters);

  protected set(change: Record<string, string | number | null>): void {
    // Any filter change returns to page 1 unless the page itself is changing.
    const queryParams = 'page' in change ? change : { ...change, page: null };
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }

  protected open(id: number): void {
    void this.router.navigate(['/admin/orders', id]);
  }
}
