import { Routes } from '@angular/router';
import { authGuard, guestGuard, provisionedGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/login/login'),
  },
  { path: 'error', loadComponent: () => import('./features/error/error-page') },
  {
    path: '',
    // A signed-in user is provisioned (POST /api/v1/me) before the first page renders; signed-out visitors pass.
    canActivateChild: [provisionedGuard],
    children: [
      { path: '', loadComponent: () => import('./features/home/home').then((m) => m.Home) },
      {
        path: 'methodology',
        loadComponent: () => import('./features/methodology/methodology-page'),
      },
      {
        path: 'assessment',
        canActivate: [authGuard],
        loadComponent: () => import('./features/assessment/questionnaire-page'),
      },
      {
        path: 'assessments',
        canActivate: [authGuard],
        loadComponent: () => import('./features/assessment/history-page'),
      },
      {
        path: 'assessments/:id',
        canActivate: [authGuard],
        loadComponent: () => import('./features/assessment/result-page'),
      },
      {
        path: 'assessments/:id/recommendation',
        canActivate: [authGuard],
        loadComponent: () => import('./features/recommendation/recommendation-page'),
      },
      {
        path: 'account/data',
        canActivate: [authGuard],
        loadComponent: () => import('./features/account/your-data-page'),
      },
      {
        path: 'catalog',
        canActivate: [authGuard],
        loadComponent: () => import('./features/catalog/catalog-page'),
      },
      {
        path: 'catalog/:ticker',
        canActivate: [authGuard],
        loadComponent: () => import('./features/catalog/instrument-page'),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
