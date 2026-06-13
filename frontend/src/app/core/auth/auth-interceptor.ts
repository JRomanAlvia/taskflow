import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { AuthStore } from './auth-store';

/**
 * Attaches the bearer token to outgoing requests and ends the session when a
 * protected call answers 401 (expired/invalid token). 401s from the public
 * auth endpoints are left to the caller — a failed login must show its
 * generic message, not trigger a redirect.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const store = inject(AuthStore);

  const token = store.token();
  const request = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(request).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        !isPublicAuthEndpoint(req.url)
      ) {
        store.logout();
      }
      return throwError(() => error);
    }),
  );
};

/** The only endpoints whose own 401 must not end the session (a failed login). */
const PUBLIC_AUTH_PATHS = ['/api/auth/login', '/api/auth/register'];

function isPublicAuthEndpoint(url: string): boolean {
  // Compare on the path alone, so a query/fragment can't smuggle a match, and
  // require an exact endpoint suffix so e.g. /api/auth/login-history is not exempt.
  const path = url.split(/[?#]/, 1)[0];
  return PUBLIC_AUTH_PATHS.some((endpoint) => path.endsWith(endpoint));
}
