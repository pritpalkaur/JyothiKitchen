import { Routes } from '@angular/router';
import { adminGuard } from './core/auth/admin.guard';
import { StorefrontLayout } from './layout/storefront-layout';

export const routes: Routes = [
  {
    path: 'admin',
    children: [
      {
        path: 'login',
        loadComponent: () => import('./features/admin/login/admin-login').then((m) => m.AdminLogin),
        title: 'Admin sign in | Jyothi Kitchen',
      },
      {
        path: '',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/admin-layout').then((m) => m.AdminLayout),
        children: [
          { path: '', pathMatch: 'full', redirectTo: 'orders' },
          {
            path: 'orders',
            loadComponent: () => import('./features/admin/orders/admin-orders').then((m) => m.AdminOrders),
            title: 'Orders | Admin',
          },
          {
            path: 'orders/:id',
            loadComponent: () => import('./features/admin/orders/admin-order-detail').then((m) => m.AdminOrderDetail),
            title: 'Order | Admin',
          },
          {
            path: 'menu',
            loadComponent: () => import('./features/admin/menu/admin-menu').then((m) => m.AdminMenu),
            title: 'Dishes | Admin',
          },
          {
            path: 'menu/new',
            loadComponent: () => import('./features/admin/menu/admin-dish-form').then((m) => m.AdminDishForm),
            title: 'Add dish | Admin',
          },
          {
            path: 'menu/:id',
            loadComponent: () => import('./features/admin/menu/admin-dish-form').then((m) => m.AdminDishForm),
            title: 'Edit dish | Admin',
          },
        ],
      },
    ],
  },
  {
    path: '',
    component: StorefrontLayout,
    children: [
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
        path: 'checkout',
        loadComponent: () => import('./features/checkout/checkout').then((m) => m.Checkout),
        title: 'Checkout | Jyothi Kitchen',
      },
      {
        path: 'order/:publicId',
        loadComponent: () => import('./features/checkout/order-confirmation').then((m) => m.OrderConfirmation),
        title: 'Your order | Jyothi Kitchen',
      },
      {
        path: 'track',
        loadComponent: () => import('./features/track/track-order').then((m) => m.TrackOrder),
        title: 'Track Order | Jyothi Kitchen',
      },
      { path: '**', redirectTo: '' },
    ],
  },
];
