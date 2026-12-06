import { Routes } from '@angular/router';
import { guestGuard, provisionedGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/login/login'),
  },
  { path: 'error', loadComponent: () => import('./features/error/error-page') },
  {
    path: '',
    // Public pages; a signed-in user is provisioned (POST /api/v1/me) before the first one renders.
    canActivateChild: [provisionedGuard],
    children: [
      { path: '', loadComponent: () => import('./features/home/home').then((m) => m.Home) },
    ],
  },
  { path: '**', redirectTo: '' },
];
