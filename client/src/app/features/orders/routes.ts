import { Routes } from '@angular/router';
import { authGuard } from '../../../core/guards/auth-guard';

export const orderRoutes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('../orders.component').then(m => m.OrdersComponent),
    canActivate: [authGuard]
  },
  {
    path: ':id',
    loadComponent: () =>
      import('./order-detailed/order-detailed.component').then(m => m.OrderDetailedComponent),
    canActivate: [authGuard]
  }
];