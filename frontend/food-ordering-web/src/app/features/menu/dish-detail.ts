import { CurrencyPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { OptionGroup } from '../../core/api/api.models';
import { describeError, menuItemResource } from '../../core/api/catalogue-api';
import { CartService } from '../../core/cart/cart';
import { DietBadges } from '../../shared/diet-badges';
import { LoadState } from '../../shared/load-state';

@Component({
  selector: 'app-dish-detail',
  imports: [RouterLink, CurrencyPipe, DietBadges, LoadState],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="mx-auto max-w-4xl px-4 py-8">
      <a routerLink="/menu" class="text-sm font-medium text-brand-700 hover:underline">← Back to menu</a>

      <app-load-state [loading]="dish.isLoading()" [error]="dish.error() ? errorText(dish.error()) : null" (retry)="dish.reload()" />

      @if (dish.hasValue() && !dish.isLoading()) {
        @let d = dish.value();
        <div class="mt-4 grid gap-8 md:grid-cols-2">
          @if (d.imageUrl) {
            <img [src]="d.imageUrl" [alt]="d.name" class="h-72 w-full rounded-2xl object-cover" />
          } @else {
            <div class="grid h-72 place-items-center rounded-2xl bg-gradient-to-br from-brand-50 to-brand-100 text-8xl" aria-hidden="true">🍛</div>
          }

          <div>
            <p class="text-sm font-medium text-brand-700">{{ d.categoryName }}</p>
            <h1 class="mt-1 font-display text-3xl font-bold">{{ d.name }}</h1>
            <div class="mt-2"><app-diet-badges [vegetarian]="d.isVegetarian" [vegan]="d.isVegan" [spice]="d.spiceLevel" /></div>
            @if (d.description) {
              <p class="mt-3 text-ink/70">{{ d.description }}</p>
            }
            <p class="mt-3 text-xl font-semibold text-brand-700">{{ d.price | currency: 'SGD' : 'S$' }}</p>
          </div>
        </div>

        <form class="mt-8 space-y-6" (submit)="$event.preventDefault(); addToCart()">
          @for (g of d.optionGroups; track g.id) {
            <fieldset class="rounded-2xl bg-white p-5 ring-1 ring-brand-100">
              <legend class="px-1 font-display font-semibold">
                {{ g.name }}
                <span class="ml-2 text-xs font-normal text-ink/60">{{ ruleText(g) }}</span>
              </legend>
              @if (g.description) {
                <p class="mb-3 text-sm text-ink/60">{{ g.description }}</p>
              }
              <div class="grid gap-2 sm:grid-cols-2">
                @for (c of g.choices; track c.id) {
                  <label class="flex cursor-pointer items-center justify-between gap-3 rounded-xl px-3 py-2 ring-1 ring-brand-100 has-checked:bg-brand-50 has-checked:ring-brand-400"
                    [class.opacity-50]="!c.isAvailable">
                    <span class="flex items-center gap-2 text-sm">
                      <input [type]="g.selectionType === 'Single' ? 'radio' : 'checkbox'" [name]="'g' + g.id" class="accent-brand-500"
                        [checked]="isSelected(g.id, c.id)" [disabled]="!c.isAvailable"
                        (change)="toggle(g, c.id)" />
                      {{ c.name }}
                      @if (!c.isAvailable) { <span class="text-xs">(unavailable)</span> }
                    </span>
                    @if (c.priceAdjustment !== 0) {
                      <span class="text-sm text-ink/70">{{ c.priceAdjustment > 0 ? '+' : '−' }}{{ abs(c.priceAdjustment) | currency: 'SGD' : 'S$' }}</span>
                    }
                  </label>
                }
              </div>
              @if (showErrors() && groupError(g); as err) {
                <p class="mt-2 text-sm text-red-700" role="alert">{{ err }}</p>
              }
            </fieldset>
          }

          <div class="sticky bottom-0 -mx-4 flex flex-wrap items-center justify-between gap-4 border-t border-brand-100 bg-cream/95 px-4 py-4 backdrop-blur">
            <div class="flex items-center gap-3">
              <span class="text-sm font-medium">Qty</span>
              <div class="flex items-center rounded-full bg-white ring-1 ring-brand-200">
                <button type="button" class="px-3 py-1 text-lg" aria-label="Decrease quantity" (click)="qty.set(qtyMinus())">−</button>
                <span class="w-8 text-center font-semibold" aria-live="polite">{{ qty() }}</span>
                <button type="button" class="px-3 py-1 text-lg" aria-label="Increase quantity" (click)="qty.set(qtyPlus())">+</button>
              </div>
            </div>
            @if (d.isAvailable) {
              <button type="submit" class="rounded-full bg-brand-500 px-6 py-3 font-semibold text-white hover:bg-brand-600">
                Add {{ qty() }} to cart · {{ unitPrice() * qty() | currency: 'SGD' : 'S$' }}
              </button>
            } @else {
              <span class="font-medium text-ink/60">Sold out today</span>
            }
          </div>
        </form>
      }
    </div>
  `,
})
export class DishDetail {
  private readonly cart = inject(CartService);
  private readonly router = inject(Router);

  readonly slug = input<string>(); // route param
  protected readonly dish = menuItemResource(this.slug);
  protected readonly errorText = describeError;
  protected readonly abs = Math.abs;

  protected readonly qty = signal(1);
  protected readonly qtyMinus = () => Math.max(1, this.qty() - 1);
  protected readonly qtyPlus = () => Math.min(20, this.qty() + 1);
  protected readonly showErrors = signal(false);

  /** groupId -> selected choice ids; reset to defaults whenever a new dish loads. */
  protected readonly selected = linkedSignal<Record<number, number[]>>(() => {
    const d = this.dish.hasValue() ? this.dish.value() : undefined;
    const initial: Record<number, number[]> = {};
    for (const g of d?.optionGroups ?? []) {
      initial[g.id] = g.choices.filter((c) => c.isDefault && c.isAvailable).map((c) => c.id);
    }
    return initial;
  });

  protected readonly unitPrice = computed(() => {
    if (!this.dish.hasValue()) return 0;
    const d = this.dish.value();
    const sel = this.selected();
    let price = d.price;
    for (const g of d.optionGroups) {
      for (const c of g.choices) if (sel[g.id]?.includes(c.id)) price += c.priceAdjustment;
    }
    return Math.round(price * 100) / 100;
  });

  protected isSelected(groupId: number, choiceId: number): boolean {
    return this.selected()[groupId]?.includes(choiceId) ?? false;
  }

  protected toggle(g: OptionGroup, choiceId: number): void {
    this.selected.update((sel) => {
      const current = sel[g.id] ?? [];
      let next: number[];
      if (g.selectionType === 'Single') next = [choiceId];
      else if (current.includes(choiceId)) next = current.filter((id) => id !== choiceId);
      else if (current.length >= g.maxSelections) next = current; // at the limit; ignore
      else next = [...current, choiceId];
      return { ...sel, [g.id]: next };
    });
  }

  protected ruleText(g: OptionGroup): string {
    if (g.selectionType === 'Single') return g.isRequired ? 'Required' : 'Optional';
    const min = g.isRequired ? Math.max(1, g.minSelections) : g.minSelections;
    if (min > 0) return `Choose ${min}–${g.maxSelections}`;
    return `Optional, up to ${g.maxSelections}`;
  }

  protected groupError(g: OptionGroup): string | null {
    const n = this.selected()[g.id]?.length ?? 0;
    const min = g.isRequired ? Math.max(1, g.minSelections) : g.minSelections;
    if (n < min) return min === 1 ? `Please choose a ${g.name.toLowerCase()}.` : `Please choose at least ${min}.`;
    if (n > g.maxSelections) return `Choose at most ${g.maxSelections}.`;
    return null;
  }

  protected addToCart(): void {
    if (!this.dish.hasValue()) return;
    const d = this.dish.value();
    if (!d.isAvailable) return;
    if (d.optionGroups.some((g) => this.groupError(g))) {
      this.showErrors.set(true);
      return;
    }
    const sel = this.selected();
    const details: string[] = [];
    const selections: number[] = [];
    for (const g of d.optionGroups) {
      const names = g.choices.filter((c) => sel[g.id]?.includes(c.id)).map((c) => c.name);
      if (names.length) details.push(`${g.name}: ${names.join(', ')}`);
      selections.push(...(sel[g.id] ?? []));
    }
    this.cart.add({ kind: 'item', slug: d.slug, name: d.name, unitPrice: this.unitPrice(), details, selections }, this.qty());
    void this.router.navigate(['/cart']);
  }
}
