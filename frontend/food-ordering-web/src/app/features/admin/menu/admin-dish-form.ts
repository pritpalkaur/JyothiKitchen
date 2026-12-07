import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, DestroyRef, effect, inject, input, signal, untracked } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { SpiceLevel } from '../../../core/api/api.models';
import { describeError } from '../../../core/api/catalogue-api';
import { AdminApi, adminCategoriesResource, AdminMenuItem, adminOptionGroupsResource, SaveMenuItem } from '../admin-api';

const SPICE: SpiceLevel[] = ['None', 'Mild', 'Medium', 'Hot'];
const MAX_IMAGE_BYTES = 2 * 1024 * 1024;
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

function emptyForm(): SaveMenuItem {
  return {
    name: '', description: '', categoryId: 0, price: 0, isVegetarian: false, isVegan: false,
    spiceLevel: 'None', isAvailable: true, isFeatured: false, displayOrder: 0, optionGroupIds: [],
  };
}

@Component({
  selector: 'app-admin-dish-form',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a routerLink="/admin/menu" class="text-sm font-medium text-brand-700 hover:underline">← All dishes</a>
    <h1 class="mt-2 font-display text-2xl font-bold">{{ isNew() ? 'Add a dish' : 'Edit ' + (saved()?.name ?? 'dish') }}</h1>
    @if (saved(); as s) {
      <p class="text-sm text-ink/60">Customers see it at <a [routerLink]="['/menu', s.slug]" target="_blank" class="text-brand-700 hover:underline">/menu/{{ s.slug }}</a></p>
    }

    @if (loadError()) {
      <p class="mt-4 rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ loadError() }}</p>
    } @else if (loading()) {
      <p class="mt-8 text-ink/60" role="status">Loading…</p>
    } @else {
      <div class="mt-6 grid gap-6 lg:grid-cols-[1fr_20rem]">
        <form class="space-y-5 rounded-xl bg-white p-6 ring-1 ring-gray-200" (submit)="$event.preventDefault(); save()" novalidate>
          @if (formError()) {
            <p class="rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{{ formError() }}</p>
          }
          @if (notice()) {
            <p class="rounded-lg bg-green-50 p-3 text-sm text-green-800" role="status">{{ notice() }}</p>
          }

          <label class="block text-sm font-medium">
            Name <span class="text-red-600">*</span>
            <input [value]="f().name" (input)="patch({ name: val($event) })" maxlength="150" required
              class="mt-1 w-full rounded-lg px-3 py-2 ring-1 outline-none focus:ring-2 focus:ring-brand-500" [class]="err('name') ? 'ring-red-400' : 'ring-gray-300'" />
            @if (err('name'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
          </label>

          <label class="block text-sm font-medium">
            Description
            <textarea rows="3" [value]="f().description ?? ''" (input)="patch({ description: val($event) })" maxlength="1000"
              class="mt-1 w-full rounded-lg px-3 py-2 ring-1 ring-gray-300 outline-none focus:ring-2 focus:ring-brand-500"></textarea>
            <span class="mt-1 block text-right text-xs text-ink/50">{{ (f().description ?? '').length }}/1000</span>
          </label>

          <div class="grid gap-4 sm:grid-cols-3">
            <label class="block text-sm font-medium sm:col-span-2">
              Category <span class="text-red-600">*</span>
              <select (change)="patch({ categoryId: +val($event) })"
                class="mt-1 w-full rounded-lg px-3 py-2 ring-1" [class]="err('categoryId') ? 'ring-red-400' : 'ring-gray-300'">
                <option value="0" [selected]="!f().categoryId" disabled>Choose…</option>
                @for (c of categories.value() ?? []; track c.id) {
                  <option [value]="c.id" [selected]="f().categoryId === c.id">{{ c.name }}{{ c.isActive ? '' : ' (hidden)' }}</option>
                }
              </select>
              @if (err('categoryId'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
            </label>
            <label class="block text-sm font-medium">
              Price (S$, incl. GST) <span class="text-red-600">*</span>
              <input type="number" min="0" max="1000" step="0.01" inputmode="decimal" [value]="f().price" (input)="patch({ price: +val($event) })"
                class="mt-1 w-full rounded-lg px-3 py-2 ring-1 outline-none focus:ring-2 focus:ring-brand-500" [class]="err('price') ? 'ring-red-400' : 'ring-gray-300'" />
              @if (err('price'); as e) { <span class="mt-1 block text-xs text-red-700">{{ e }}</span> }
            </label>
          </div>

          <div class="grid gap-4 sm:grid-cols-3">
            <label class="block text-sm font-medium">
              Spice level
              <select (change)="patch({ spiceLevel: $any(val($event)) })" class="mt-1 w-full rounded-lg px-3 py-2 ring-1 ring-gray-300">
                @for (s of spice; track s) { <option [value]="s" [selected]="f().spiceLevel === s">{{ s === 'None' ? 'Not spicy' : s }}</option> }
              </select>
            </label>
            <label class="block text-sm font-medium">
              Menu position
              <input type="number" min="0" max="10000" step="1" [value]="f().displayOrder" (input)="patch({ displayOrder: +val($event) })"
                class="mt-1 w-full rounded-lg px-3 py-2 ring-1 ring-gray-300" />
              <span class="mt-1 block text-xs text-ink/50">Lower numbers show first.</span>
            </label>
          </div>

          <fieldset class="flex flex-wrap gap-x-6 gap-y-2 text-sm">
            <legend class="sr-only">Flags</legend>
            <label class="flex items-center gap-2"><input type="checkbox" class="accent-brand-500" [checked]="f().isVegetarian" (change)="patch({ isVegetarian: chk($event), isVegan: chk($event) && f().isVegan })" /> Vegetarian</label>
            <label class="flex items-center gap-2"><input type="checkbox" class="accent-brand-500" [checked]="f().isVegan" (change)="patch({ isVegan: chk($event), isVegetarian: chk($event) || f().isVegetarian })" /> Vegan</label>
            <label class="flex items-center gap-2"><input type="checkbox" class="accent-brand-500" [checked]="f().isAvailable" (change)="patch({ isAvailable: chk($event) })" /> Available to order</label>
            <label class="flex items-center gap-2"><input type="checkbox" class="accent-brand-500" [checked]="f().isFeatured" (change)="patch({ isFeatured: chk($event) })" /> Featured on home page</label>
          </fieldset>

          <fieldset>
            <legend class="text-sm font-medium">Customer options</legend>
            <p class="text-xs text-ink/50">Choices customers make when ordering this dish.</p>
            <div class="mt-2 grid gap-2 sm:grid-cols-2">
              @for (g of optionGroups.value() ?? []; track g.id) {
                <label class="flex cursor-pointer gap-2 rounded-lg p-2 text-sm ring-1 ring-gray-200 has-checked:bg-brand-50 has-checked:ring-brand-300">
                  <input type="checkbox" class="mt-0.5 accent-brand-500" [checked]="f().optionGroupIds.includes(g.id)" (change)="toggleGroup(g.id, chk($event))" />
                  <span><span class="font-medium">{{ g.name }}</span><span class="block text-xs text-ink/50">{{ g.choices.join(', ') }}</span></span>
                </label>
              }
            </div>
          </fieldset>

          <div class="flex items-center gap-3 border-t border-gray-100 pt-4">
            <button type="submit" [disabled]="saving()" class="rounded-full bg-brand-500 px-6 py-2.5 font-semibold text-white hover:bg-brand-600 disabled:opacity-60">
              {{ saving() ? 'Saving…' : isNew() ? 'Create dish' : 'Save changes' }}
            </button>
            <a routerLink="/admin/menu" class="text-sm text-ink/60 hover:underline">Cancel</a>
          </div>
        </form>

        <!-- Picture -->
        <aside class="h-fit rounded-xl bg-white p-5 ring-1 ring-gray-200">
          <h2 class="font-semibold">Picture</h2>
          @if (isNew()) {
            <p class="mt-2 text-sm text-ink/60">Choose a picture now; it uploads when you create the dish.</p>
          }
          <div class="mt-3 overflow-hidden rounded-lg bg-brand-50">
            @if (previewUrl() ?? saved()?.imageUrl; as src) {
              <img [src]="src" alt="Dish picture preview" class="aspect-[4/3] w-full object-cover" />
            } @else {
              <div class="grid aspect-[4/3] place-items-center text-6xl" aria-hidden="true">🍛</div>
            }
          </div>
          @if (imageError()) { <p class="mt-2 text-sm text-red-700" role="alert">{{ imageError() }}</p> }
          <label class="mt-3 block cursor-pointer rounded-lg border-2 border-dashed border-gray-300 p-3 text-center text-sm hover:border-brand-400 hover:bg-brand-50">
            <input type="file" accept="image/jpeg,image/png,image/webp" class="sr-only" (change)="pick($event)" [disabled]="uploading()" />
            {{ uploading() ? 'Uploading…' : 'Choose picture' }}
            <span class="block text-xs text-ink/50">JPEG, PNG or WebP, up to 2 MB</span>
          </label>
          @if (!isNew() && saved()?.imageUrl && !pendingFile()) {
            <button type="button" (click)="removeImage()" [disabled]="uploading()" class="mt-2 w-full text-sm text-red-700 hover:underline disabled:opacity-50">Remove picture</button>
          }
        </aside>
      </div>
    }
  `,
})
export class AdminDishForm {
  private readonly api = inject(AdminApi);
  private readonly router = inject(Router);

  readonly id = input<string>(); // route param; undefined on /admin/menu/new
  protected readonly isNew = computed(() => !this.id());

  protected readonly categories = adminCategoriesResource();
  protected readonly optionGroups = adminOptionGroupsResource();
  protected readonly spice = SPICE;

  protected readonly f = signal<SaveMenuItem>(emptyForm());
  protected readonly saved = signal<AdminMenuItem | null>(null);
  protected readonly loading = signal(false);
  protected readonly loadError = signal<string | null>(null);
  protected readonly saving = signal(false);
  protected readonly uploading = signal(false);
  protected readonly formError = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly fieldErrors = signal<Record<string, string>>({});
  protected readonly imageError = signal<string | null>(null);
  protected readonly pendingFile = signal<File | null>(null);
  protected readonly previewUrl = signal<string | null>(null);

  constructor() {
    // Load the dish whenever the route id changes.
    effect(() => {
      const id = this.id();
      // Only the id is a dependency; everything else here must not re-trigger the effect.
      untracked(() => {
        this.reset();
        if (id) void this.load(Number(id));
      });
    });
    inject(DestroyRef).onDestroy(() => this.setPreview(null));
  }

  protected val(e: Event): string {
    return (e.target as HTMLInputElement).value;
  }

  protected chk(e: Event): boolean {
    return (e.target as HTMLInputElement).checked;
  }

  protected patch(change: Partial<SaveMenuItem>): void {
    this.f.update((v) => ({ ...v, ...change }));
    this.notice.set(null);
  }

  protected err(field: string): string | undefined {
    return this.fieldErrors()[field];
  }

  protected toggleGroup(id: number, on: boolean): void {
    const ids = this.f().optionGroupIds;
    this.patch({ optionGroupIds: on ? [...ids, id] : ids.filter((x) => x !== id) });
  }

  protected pick(e: Event): void {
    const input = e.target as HTMLInputElement;
    const file = input.files?.[0];
    input.value = ''; // allow picking the same file again
    if (!file) return;
    this.imageError.set(null);
    if (!IMAGE_TYPES.includes(file.type)) return this.imageError.set('Choose a JPEG, PNG or WebP picture.');
    if (file.size > MAX_IMAGE_BYTES) return this.imageError.set('That picture is larger than 2 MB.');

    if (this.isNew()) {
      this.pendingFile.set(file);
      this.setPreview(URL.createObjectURL(file));
    } else {
      void this.upload(Number(this.id()), file);
    }
  }

  protected async removeImage(): Promise<void> {
    const id = Number(this.id());
    this.uploading.set(true);
    this.imageError.set(null);
    try {
      this.saved.set(await firstValueFrom(this.api.removeImage(id)));
    } catch (e) {
      this.imageError.set(describeError(e));
    } finally {
      this.uploading.set(false);
    }
  }

  protected async save(): Promise<void> {
    const body = this.clientValidate();
    if (!body) return;

    this.saving.set(true);
    this.formError.set(null);
    this.fieldErrors.set({});
    try {
      if (this.isNew()) {
        const created = await firstValueFrom(this.api.createMenuItem(body));
        const file = this.pendingFile();
        if (file) await this.upload(created.id, file);
        await this.router.navigate(['/admin/menu', created.id], { replaceUrl: true });
      } else {
        this.saved.set(await firstValueFrom(this.api.updateMenuItem(Number(this.id()), body)));
        this.notice.set('Saved.');
      }
    } catch (e) {
      this.showServerErrors(e);
    } finally {
      this.saving.set(false);
    }
  }

  private async upload(id: number, file: File): Promise<void> {
    this.uploading.set(true);
    this.imageError.set(null);
    try {
      const updated = await firstValueFrom(this.api.uploadImage(id, file));
      this.saved.set(updated);
      this.pendingFile.set(null);
      this.setPreview(null);
    } catch (e) {
      this.imageError.set(`Picture not uploaded: ${describeError(e)}`);
    } finally {
      this.uploading.set(false);
    }
  }

  private async load(id: number): Promise<void> {
    this.loading.set(true);
    try {
      const item = await firstValueFrom(this.api.getMenuItem(id));
      this.saved.set(item);
      this.f.set({
        name: item.name, description: item.description ?? '', categoryId: item.categoryId, price: item.price,
        isVegetarian: item.isVegetarian, isVegan: item.isVegan, spiceLevel: item.spiceLevel, isAvailable: item.isAvailable,
        isFeatured: item.isFeatured, displayOrder: item.displayOrder, optionGroupIds: [...item.optionGroupIds],
      });
    } catch (e) {
      this.loadError.set(describeError(e));
    } finally {
      this.loading.set(false);
    }
  }

  private reset(): void {
    this.f.set(emptyForm());
    this.saved.set(null);
    this.loadError.set(null);
    this.formError.set(null);
    this.fieldErrors.set({});
    this.pendingFile.set(null);
    this.setPreview(null);
  }

  /** Quick checks so obvious mistakes don't need a round trip; the server validates everything again. */
  private clientValidate(): SaveMenuItem | null {
    const v = this.f();
    const errors: Record<string, string> = {};
    if (v.name.trim().length < 2) errors['name'] = 'Enter a name (at least 2 characters).';
    if (!v.categoryId) errors['categoryId'] = 'Choose a category.';
    if (!Number.isFinite(v.price) || v.price < 0 || v.price > 1000) errors['price'] = 'Enter a price between 0 and 1000.';
    else if (Math.round(v.price * 100) / 100 !== v.price) errors['price'] = 'Use at most 2 decimal places.';
    this.fieldErrors.set(errors);
    if (Object.keys(errors).length) {
      this.formError.set('Please fix the highlighted fields.');
      return null;
    }
    return { ...v, name: v.name.trim(), description: v.description?.trim() || null };
  }

  private showServerErrors(e: unknown): void {
    if (e instanceof HttpErrorResponse && e.status === 400 && e.error?.errors) {
      const errors: Record<string, string> = {};
      for (const [key, messages] of Object.entries(e.error.errors as Record<string, string[]>)) errors[key] = messages[0];
      this.fieldErrors.set(errors);
      this.formError.set('Please fix the highlighted fields.');
    } else {
      this.formError.set(describeError(e));
    }
  }

  private setPreview(url: string | null): void {
    const old = this.previewUrl();
    if (old) URL.revokeObjectURL(old);
    this.previewUrl.set(url);
  }
}
