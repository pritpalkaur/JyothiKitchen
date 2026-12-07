import { ChangeDetectionStrategy, Component } from '@angular/core';

@Component({
  selector: 'app-home',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="bg-gradient-to-br from-brand-50 to-brand-100">
      <div class="mx-auto max-w-7xl px-4 py-20 text-center">
        <h1 class="font-display text-4xl font-bold md:text-5xl">Freshly made at <span class="text-brand-600">Jyothi Kitchen</span></h1>
        <p class="mx-auto mt-4 max-w-xl text-lg text-ink/70">Order online for delivery or self-pickup anywhere in Singapore.</p>
        <div class="mt-8 flex justify-center gap-3">
          <button type="button" class="rounded-full bg-brand-500 px-6 py-3 font-semibold text-white hover:bg-brand-600">Delivery</button>
          <button type="button" class="rounded-full border-2 border-brand-500 px-6 py-3 font-semibold text-brand-700 hover:bg-brand-50">Self-Pickup</button>
        </div>
      </div>
    </section>
  `,
})
export class Home {}
