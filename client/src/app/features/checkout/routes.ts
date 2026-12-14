import { Routes } from '@angular/router';
import { authGuard } from '../../../core/guards/auth-guard';
import { emptyCartGuard } from '../../../core/guards/empty-cart.guard';
import { paymentIntentResolver } from '../../payment-intent-resolver';

export const checkoutRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./checkout.component').then(m => m.CheckoutComponent),
    canActivate: [authGuard, emptyCartGuard],
    resolve: { paymentIntent: paymentIntentResolver }
  }
];