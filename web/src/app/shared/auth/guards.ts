import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { Auth } from './auth';

export const visitorOnly: CanActivateFn = async () => {
  const auth = inject(Auth);
  const router = inject(Router);

  const isSignedIn = await auth.isSignedIn();
  if (isSignedIn) {
    return router.parseUrl('/search');
  }
  return true;
};

export const signedInOnly: CanActivateFn = async () => {
  const auth = inject(Auth);
  const router = inject(Router);

  const isSignedIn = await auth.isSignedIn();
  if (isSignedIn) {
    return true;
  }
  return router.parseUrl('/');
};
