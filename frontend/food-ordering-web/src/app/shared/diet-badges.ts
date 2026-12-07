import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { SpiceLevel } from '../core/api/api.models';

const CHILLIES: Record<SpiceLevel, number> = { None: 0, Mild: 1, Medium: 2, Hot: 3 };

@Component({
  selector: 'app-diet-badges',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="inline-flex flex-wrap items-center gap-1.5 text-xs font-medium">
      @if (vegan()) {
        <span class="rounded-full bg-green-100 px-2 py-0.5 text-green-800">Vegan</span>
      } @else if (vegetarian()) {
        <span class="rounded-full bg-green-100 px-2 py-0.5 text-green-800">Veg</span>
      }
      @if (chillies() > 0) {
        <span class="rounded-full bg-red-50 px-2 py-0.5 text-red-700" [attr.aria-label]="spice() + ' spice'" [title]="spice() + ' spice'">
          {{ '🌶'.repeat(chillies()) }}
        </span>
      }
    </span>
  `,
})
export class DietBadges {
  readonly vegetarian = input(false);
  readonly vegan = input(false);
  readonly spice = input<SpiceLevel>('None');
  protected readonly chillies = computed(() => CHILLIES[this.spice()] ?? 0);
}
