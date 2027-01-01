import { Routes } from '@angular/router';
import { signedInOnly, visitorOnly } from './shared/auth/guards';

export const routes: Routes = [
  {
    path: '',
    canActivate: [visitorOnly],
    loadComponent: () => import('./visitor-home/visitor-home').then((file) => file.VisitorHome),
  },
  {
    path: 'sign-up',
    canActivate: [visitorOnly],
    data: { isNewAccount: true },
    loadComponent: () => import('./account/account').then((file) => file.Account),
  },
  {
    path: 'sign-in',
    canActivate: [visitorOnly],
    loadComponent: () => import('./account/account').then((file) => file.Account),
  },
  {
    path: 'search',
    canActivate: [signedInOnly],
    loadComponent: () => import('./search/search').then((file) => file.Search),
  },
  { path: '**', redirectTo: '' },
];
