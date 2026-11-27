import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./pages/login/login.component').then(m => m.LoginComponent) },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  { path: 'dashboard', canActivate: [authGuard], loadComponent: () => import('./pages/dashboard/dashboard.component').then(m => m.DashboardComponent) },
  { path: 'orders', canActivate: [authGuard], loadComponent: () => import('./pages/orders-list/orders-list.component').then(m => m.OrdersListComponent) },
  { path: 'orders/new', canActivate: [authGuard], loadComponent: () => import('./pages/new-order/new-order.component').then(m => m.NewOrderComponent) },
  { path: 'orders/:id', canActivate: [authGuard], loadComponent: () => import('./pages/order-detail/order-detail.component').then(m => m.OrderDetailComponent) },
  { path: 'users', canActivate: [authGuard], loadComponent: () => import('./pages/users/users.component').then(m => m.UsersComponent) },
  { path: '**', redirectTo: 'dashboard' }
];
