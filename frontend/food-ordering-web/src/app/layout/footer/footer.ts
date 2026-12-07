import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { StoreInfoService } from '../../core/store/store-info';

@Component({
  selector: 'app-footer',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <footer class="bg-ink text-sm text-white/70">
      <div class="mx-auto grid max-w-7xl gap-6 px-4 py-10 md:grid-cols-3">
        <div>
          <p class="font-display text-base font-semibold text-white">Jyothi Kitchen</p>
          @if (store.info(); as info) {
            <p class="mt-2">{{ info.addressLine }}, Singapore {{ info.postalCode }}</p>
            <p><a class="hover:text-white" [href]="'tel:' + info.phoneNumber">{{ info.phoneNumber }}</a></p>
            <p><a class="hover:text-white" [href]="'mailto:' + info.email">{{ info.email }}</a></p>
          }
        </div>
        <div>
          <p class="font-semibold text-white">Opening hours</p>
          @if (store.info(); as info) {
            <ul class="mt-2 space-y-0.5">
              @for (h of info.openingHours; track h.dayOfWeek) {
                <li class="flex justify-between gap-4 md:max-w-56">
                  <span>{{ h.dayOfWeek }}</span><span>{{ h.isClosed ? 'Closed' : h.opensAt + '–' + h.closesAt }}</span>
                </li>
              }
            </ul>
          }
        </div>
        <nav class="flex flex-col gap-1" aria-label="Footer">
          <p class="font-semibold text-white">Order</p>
          <a routerLink="/menu" class="hover:text-white">Menu</a>
          <a routerLink="/deals" class="hover:text-white">Deals</a>
          <a routerLink="/track" class="hover:text-white">Track Order</a>
          <a routerLink="/cart" class="hover:text-white">Cart</a>
        </nav>
      </div>
      <div class="border-t border-white/10">
        <div class="mx-auto flex max-w-7xl flex-col gap-2 px-4 py-4 md:flex-row md:justify-between">
          <p>&copy; {{ year }} Jyothi Kitchen, Singapore. All prices in SGD and inclusive of 9% GST.</p>
          <p>Delivery &amp; Self-Pickup available</p>
        </div>
      </div>
    </footer>
  `,
})
export class Footer {
  protected readonly store = inject(StoreInfoService);
  protected readonly year = new Date().getFullYear();
}
