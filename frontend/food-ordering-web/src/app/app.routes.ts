import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/home/home').then((m) => m.Home),
    title: 'Jyothi Kitchen | Order Online',
  },
  {
    path: 'menu',
    loadComponent: () => import('./features/menu/menu').then((m) => m.Menu),
    title: 'Menu | Jyothi Kitchen',
  },
  {
    path: 'menu/:slug',
    loadComponent: () => import('./features/menu/dish-detail').then((m) => m.DishDetail),
    title: 'Dish | Jyothi Kitchen',
  },
  {
    path: 'deals',
    loadComponent: () => import('./features/deals/deals').then((m) => m.Deals),
    title: 'Deals | Jyothi Kitchen',
  },
  {
    path: 'deals/:slug',
    loadComponent: () => import('./features/deals/deal-detail').then((m) => m.DealDetail),
    title: 'Build a Deal | Jyothi Kitchen',
  },
  {
    path: 'cart',
    loadComponent: () => import('./features/cart/cart-page').then((m) => m.CartPage),
    title: 'Cart | Jyothi Kitchen',
  },
  {
    path: 'track',
    loadComponent: () => import('./features/track/track-order').then((m) => m.TrackOrder),
    title: 'Track Order | Jyothi Kitchen',
  },
  { path: '**', redirectTo: '' },
];
