import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, from, switchMap } from 'rxjs';
import { Auth } from './auth';

export const apiInterceptor: HttpInterceptorFn = (request, next) => {
  // The token must never leave our own site.
  if (!request.url.startsWith('/api/')) {
    return next(request);
  }

  const auth = inject(Auth);
  const router = inject(Router);

  return from(auth.getToken()).pipe(
    switchMap((token) => next(withToken(request, token))),
    catchError(async (error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        await auth.endSession();
        await router.navigateByUrl('/sign-in');
      }
      throw error;
    }),
  );
};

function withToken(request: HttpRequest<unknown>, token?: string): HttpRequest<unknown> {
  return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}
