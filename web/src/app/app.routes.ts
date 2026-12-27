import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./visitor-home/visitor-home').then((file) => file.VisitorHome),
  },
  { path: '**', redirectTo: '' },
];
