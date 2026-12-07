import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth';

@Component({
  selector: 'app-admin-login',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="grid min-h-screen place-items-center bg-gray-50 px-4">
      <form class="w-full max-w-sm space-y-5 rounded-2xl bg-white p-8 shadow-sm ring-1 ring-gray-200" (submit)="$event.preventDefault(); submit()" novalidate>
        <div class="text-center">
          <span class="mx-auto grid h-12 w-12 place-items-center rounded-full bg-brand-500 text-2xl text-white" aria-hidden="true">🔥</span>
          <h1 class="mt-3 font-display text-2xl font-bold">Admin sign in</h1>
          <p class="text-sm text-ink/60">Jyothi Kitchen</p>
        </div>

        @if (expired()) {
          <p class="rounded-lg bg-amber-50 p-3 text-sm text-amber-900" role="status">Your session ended. Please sign in again.</p>
        }
        @if (error()) {
          <p class="rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ error() }}</p>
        }

        <label class="block text-sm font-medium">
          Email
          <input type="email" autocomplete="username" required [value]="email()" (input)="email.set($any($event.target).value)"
            class="mt-1 w-full rounded-lg px-3 py-2 ring-1 ring-gray-300 outline-none focus:ring-2 focus:ring-brand-500" />
        </label>
        <label class="block text-sm font-medium">
          Password
          <input type="password" autocomplete="current-password" required [value]="password()" (input)="password.set($any($event.target).value)"
            class="mt-1 w-full rounded-lg px-3 py-2 ring-1 ring-gray-300 outline-none focus:ring-2 focus:ring-brand-500" />
        </label>

        <button type="submit" [disabled]="busy()"
          class="w-full rounded-full bg-brand-500 py-2.5 font-semibold text-white hover:bg-brand-600 disabled:opacity-60">
          {{ busy() ? 'Signing in…' : 'Sign in' }}
        </button>
      </form>
    </div>
  `,
})
export class AdminLogin {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly returnUrl = input<string>(); // query param
  readonly expired = input(false, { transform: (v: unknown) => v === '1' || v === 1 || v === true });

  protected readonly email = signal('');
  protected readonly password = signal('');
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async submit(): Promise<void> {
    const email = this.email().trim();
    const password = this.password();
    if (!email || !password || !email.includes('@')) {
      this.error.set('Enter your email and password.');
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.auth.login(email, password);
      if (!this.auth.isAdmin()) {
        await this.auth.logout();
        this.error.set('This account does not have admin access.');
        return;
      }
      const target = this.returnUrl();
      // Only follow in-app admin paths, never an external URL.
      await this.router.navigateByUrl(target?.startsWith('/admin') && !target.startsWith('//') ? target : '/admin');
    } catch (e) {
      this.error.set(this.message(e));
    } finally {
      this.busy.set(false);
    }
  }

  private message(e: unknown): string {
    if (e instanceof HttpErrorResponse) {
      if (e.status === 0) return 'Cannot reach the server. Is the API running?';
      if (e.status === 429) return 'Too many attempts. Wait a minute and try again.';
      if (e.error?.detail) return e.error.detail;
    }
    return 'Sign in failed. Please try again.';
  }
}
