import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { CartService } from '../../core/cart/cart';

@Component({
  selector: 'app-header',
  imports: [RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="sticky top-0 z-40 border-b border-brand-100 bg-white/95 backdrop-blur">
      <div class="mx-auto flex h-16 max-w-7xl items-center justify-between gap-4 px-4">
        <a routerLink="/" class="flex items-center gap-2" aria-label="Jyothi Kitchen home" (click)="open.set(false)">
          <span class="grid h-9 w-9 place-items-center rounded-full bg-brand-500 text-lg text-white" aria-hidden="true">🔥</span>
          <span class="font-display text-xl font-bold text-ink">Jyothi <span class="text-brand-600">Kitchen</span></span>
        </a>
        <nav class="hidden gap-6 text-sm font-medium md:flex" aria-label="Main">
          @for (l of links; track l.path) {
            <a [routerLink]="l.path" routerLinkActive="text-brand-600" ariaCurrentWhenActive="page" class="hover:text-brand-600">{{ l.label }}</a>
          }
        </nav>
        <div class="flex items-center gap-2">
          <a routerLink="/cart" (click)="open.set(false)"
            class="rounded-full bg-brand-500 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-600"
            [attr.aria-label]="'Cart, ' + cart.count() + ' items'">
            Cart ({{ cart.count() }})
          </a>
          <button type="button" class="rounded-lg p-2 md:hidden" (click)="open.set(!open())"
            [attr.aria-expanded]="open()" aria-controls="mobile-nav" aria-label="Menu">
            <span class="block text-xl leading-none" aria-hidden="true">{{ open() ? '✕' : '☰' }}</span>
          </button>
        </div>
      </div>
      @if (open()) {
        <nav id="mobile-nav" class="border-t border-brand-100 bg-white px-4 py-2 md:hidden" aria-label="Main mobile">
          @for (l of links; track l.path) {
            <a [routerLink]="l.path" routerLinkActive="text-brand-600" ariaCurrentWhenActive="page" (click)="open.set(false)"
              class="block py-3 font-medium hover:text-brand-600">{{ l.label }}</a>
          }
        </nav>
      }
    </header>
  `,
})
export class Header {
  protected readonly cart = inject(CartService);
  protected readonly open = signal(false);
  protected readonly links = [
    { path: '/menu', label: 'Menu' },
    { path: '/deals', label: 'Deals' },
    { path: '/track', label: 'Track Order' },
  ];
}
