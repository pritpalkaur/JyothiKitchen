import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** Loading spinner or error message with a retry button, for API-backed sections. */
@Component({
  selector: 'app-load-state',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (error()) {
      <div class="mx-auto max-w-md rounded-2xl border border-red-200 bg-red-50 p-6 text-center" role="alert">
        <p class="text-red-800">{{ error() }}</p>
        <button type="button" (click)="retry.emit()"
          class="mt-4 rounded-full bg-brand-500 px-5 py-2 text-sm font-semibold text-white hover:bg-brand-600">
          Try again
        </button>
      </div>
    } @else if (loading()) {
      <div class="flex justify-center py-16" role="status" aria-live="polite">
        <span class="h-8 w-8 animate-spin rounded-full border-4 border-brand-200 border-t-brand-500"></span>
        <span class="sr-only">Loading…</span>
      </div>
    }
  `,
})
export class LoadState {
  readonly loading = input(false);
  readonly error = input<string | null>(null);
  readonly retry = output<void>();
}
