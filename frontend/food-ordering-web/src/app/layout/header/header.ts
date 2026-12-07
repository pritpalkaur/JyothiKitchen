import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-header',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="sticky top-0 z-40 border-b border-brand-100 bg-white/95 backdrop-blur">
      <div class="mx-auto flex h-16 max-w-7xl items-center justify-between px-4">
        <a routerLink="/" class="flex items-center gap-2" aria-label="Jyothi Kitchen home">
          <span class="grid h-9 w-9 place-items-center rounded-full bg-brand-500 text-lg text-white" aria-hidden="true">🔥</span>
          <span class="font-display text-xl font-bold text-ink">Jyothi <span class="text-brand-600">Kitchen</span></span>
        </a>
        <nav class="hidden gap-6 text-sm font-medium md:flex" aria-label="Main">
          <a routerLink="/" class="hover:text-brand-600">Menu</a>
          <a routerLink="/" class="hover:text-brand-600">Deals</a>
          <a routerLink="/" class="hover:text-brand-600">Track Order</a>
        </nav>
        <button type="button" class="rounded-full bg-brand-500 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-600">
          Cart (0)
        </button>
      </div>
    </header>
  `,
})
export class Header {}
