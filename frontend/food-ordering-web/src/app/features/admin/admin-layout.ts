import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/auth/auth';

@Component({
  selector: 'app-admin-layout',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="min-h-screen bg-gray-50">
      <header class="border-b border-gray-200 bg-ink text-white">
        <div class="mx-auto flex h-14 max-w-7xl items-center gap-6 px-4">
          <a routerLink="/admin" class="flex items-center gap-2 font-display font-bold">
            <span class="grid h-8 w-8 place-items-center rounded-full bg-brand-500" aria-hidden="true">🔥</span>
            Jyothi Kitchen <span class="rounded bg-white/15 px-1.5 py-0.5 text-xs font-medium">Admin</span>
          </a>
          <nav class="flex gap-1 text-sm" aria-label="Admin">
            <a routerLink="/admin/orders" routerLinkActive="bg-white/15" ariaCurrentWhenActive="page" class="rounded-lg px-3 py-1.5 hover:bg-white/10">Orders</a>
            <a routerLink="/admin/menu" routerLinkActive="bg-white/15" ariaCurrentWhenActive="page" class="rounded-lg px-3 py-1.5 hover:bg-white/10">Dishes</a>
          </nav>
          <div class="ml-auto flex items-center gap-3 text-sm">
            <a routerLink="/" class="hidden text-white/70 hover:text-white sm:inline">View shop ↗</a>
            <span class="hidden text-white/70 md:inline">{{ auth.user()?.email }}</span>
            <button type="button" (click)="auth.logout()" class="rounded-lg bg-white/10 px-3 py-1.5 hover:bg-white/20">Sign out</button>
          </div>
        </div>
      </header>
      <main class="mx-auto max-w-7xl px-4 py-6">
        <router-outlet />
      </main>
    </div>
  `,
})
export class AdminLayout {
  protected readonly auth = inject(AuthService);
}
