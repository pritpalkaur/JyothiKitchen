import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Signal } from '@angular/core';
import { environment } from '../../../environments/environment';
import {
  ApiProblem,
  Category,
  DealDetail,
  DealSummary,
  MenuFilters,
  MenuItemDetail,
  MenuItemSummary,
  StoreInfo,
} from './api.models';

const api = environment.apiUrl;

// Signal-based resources over the public catalogue API (Phase 5a).
// Each must be created in an injection context (component field initialiser or constructor).

export const categoriesResource = () => httpResource<Category[]>(() => `${api}/categories`);

export const menuResource = (filters: Signal<MenuFilters>) =>
  httpResource<MenuItemSummary[]>(() => {
    const params: Record<string, string> = {};
    for (const [key, value] of Object.entries(filters())) {
      if (value !== undefined && value !== '' && value !== false) params[key] = String(value);
    }
    return { url: `${api}/menu`, params };
  });

export const menuItemResource = (slug: Signal<string | undefined>) =>
  httpResource<MenuItemDetail>(() => {
    const s = slug();
    return s ? `${api}/menu/${encodeURIComponent(s)}` : undefined;
  });

export const dealsResource = () => httpResource<DealSummary[]>(() => `${api}/deals`);

export const dealResource = (slug: Signal<string | undefined>) =>
  httpResource<DealDetail>(() => {
    const s = slug();
    return s ? `${api}/deals/${encodeURIComponent(s)}` : undefined;
  });

export const storeResource = () => httpResource<StoreInfo>(() => `${api}/store`);

/** Turns a resource error into a message a customer can read. */
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'We could not reach the kitchen. Please check your connection and try again.';
    const problem = error.error as ApiProblem | null;
    if (error.status === 404) return problem?.detail ?? 'We could not find that.';
    if (problem?.detail) return problem.detail;
  }
  return 'Something went wrong. Please try again.';
}
