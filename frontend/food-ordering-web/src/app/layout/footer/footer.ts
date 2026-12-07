import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-footer',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <footer class="bg-ink text-sm text-white/70">
      <div class="mx-auto flex max-w-7xl flex-col gap-2 px-4 py-8 md:flex-row md:justify-between">
        <p>&copy; {{ year }} Jyothi Kitchen, Singapore. All prices in SGD and inclusive of 9% GST.</p>
        <p>Delivery &amp; Self-Pickup available</p>
      </div>
    </footer>
  `,
})
export class Footer {
  protected readonly year = new Date().getFullYear();
}
