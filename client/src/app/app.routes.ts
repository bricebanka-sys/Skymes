import { Routes } from '@angular/router';
import { HomeComponent } from './features/home/home.component';
import { authGuard } from '../core/guards/auth-guard';
import { adminGuard } from '../core/guards/core/guards/admin-guard';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  {
    path: 'shop',
    loadComponent: () =>
      import('./features/shop/shop.component').then(m => m.ShopComponent)
  },
  {
    path: 'shop/:id',
    loadComponent: () =>
      import('./features/shop/product-details/product-details.component').then(
        m => m.ProductDetailsComponent
      )
  },
  {
    path: 'cart',
    loadComponent: () =>
      import('./features/cart/cart.component').then(m => m.CartComponent)
  },
  {
    path: 'checkout',
    loadChildren: () =>
      import('./features/checkout/routes').then(r => r.checkoutRoutes)
  },
  {
    path: 'orders',
    loadChildren: () =>
      import('./features/orders/routes').then(r => r.orderRoutes)
  },
  {
    path: 'account',
    loadChildren: () =>
      import('./features/account/routes').then(r => r.accountRoutes)
  },
  {
    path: 'test-error',
    loadComponent: () =>
      import('./features/test-error/test-error.component').then(
        m => m.TestErrorComponent
      )
  },
  {
    path: 'not-found',
    loadComponent: () =>
      import('./shared/components/not-found/not-found.component').then(
        m => m.NotFoundComponent
      )
  },
  {
    path: 'server-error',
    loadComponent: () =>
      import('./shared/components/server-error/server-error.component').then(
        m => m.ServerErrorComponent
      )
  },
  {
    path: 'admin',
    canActivate: [authGuard, adminGuard],
    loadComponent: () =>
      import('./features/admin/admin.component').then(m => m.AdminComponent)
  },
  { path: '**', redirectTo: 'not-found', pathMatch: 'full' }
];
