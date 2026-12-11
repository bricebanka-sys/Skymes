import { Routes } from '@angular/router';
import { HomeComponent } from './features/home/home.component';
import { authGuard } from '../core/guards/auth-guard';
import { emptyCartGuard } from '../core/guards/empty-cart.guard';
import { paymentIntentResolver } from '../core/resolvers/payment-intent-resolver';
import { adminGuard } from '../core/guards/core/guards/admin-guard';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'shop', loadComponent: () => import('./features/shop/shop.component').then(m => m.ShopComponent) },
  { path: 'shop/:id', loadComponent: () => import('./features/shop/product-details/product-details.component').then(m => m.ProductDetailsComponent) }, // Route dynamique avec paramètre ID
  { path: 'cart', loadComponent: () => import('./features/cart/cart.component').then(m => m.CartComponent) },
  { path: 'checkout', loadComponent: () => import('./features/checkout/checkout.component').then(m => m.CheckoutComponent), canActivate: [authGuard, emptyCartGuard],
    resolve: { paymentIntent: paymentIntentResolver }
   },
  { path: 'account/login', loadComponent: () => import('./features/account/login/login.component').then(m => m.LoginComponent) },
  { path: 'orders', loadComponent: () => import('./features/orders.component').then(m => m.OrdersComponent), canActivate: [authGuard] },
  { path: 'orders/:id', loadComponent: () => import('./features/orders/order-detailed/order-detailed.component').then(m => m.OrderDetailedComponent), canActivate: [authGuard] },
  { path: 'account/register', loadComponent: () => import('./features/account/register/register.component').then(m => m.RegisterComponent) },

  { path: 'test-error', loadComponent: () => import('./features/test-error/test-error.component').then(m => m.TestErrorComponent) },
  { path: 'not-found', loadComponent: () => import('./shared/components/not-found/not-found.component').then(m => m.NotFoundComponent)},
  { path: 'server-error', loadComponent: () => import('./shared/components/server-error/server-error.component').then(m => m.ServerErrorComponent) },
  {
    path: 'admin',
    canActivate: [authGuard, adminGuard],
    loadComponent: () => import('./features/admin/admin.component').then(m => m.AdminComponent)
  },
  { path: '**', redirectTo: 'not-found', pathMatch: 'full' } // Route joker (wildcard) pour la redirection par défaut
];
