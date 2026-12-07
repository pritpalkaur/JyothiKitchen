import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth';

const api = environment.apiUrl;

/** Requests that need the bearer token: admin endpoints and /auth/me. Never login/refresh/logout. */
function needsToken(req: HttpRequest<unknown>): boolean {
  return req.url.startsWith(`${api}/admin/`) || req.url === `${api}/auth/me`;
}

/**
 * Adds "Authorization: Bearer <token>" to admin API calls. On a 401 it refreshes the token once
 * and retries; if that fails the session has ended and the user is sent to sign in.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!needsToken(req)) return next(req);

  const auth = inject(AuthService);
  const withToken = (r: HttpRequest<unknown>) => {
    const token = auth.accessToken;
    return token ? r.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : r;
  };

  return next(withToken(req)).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) return throwError(() => error);

      return from(auth.refresh()).pipe(
        switchMap((ok) => {
          if (!ok) {
            auth.sessionExpired();
            return throwError(() => error);
          }
          return next(withToken(req));
        }),
      );
    }),
  );
};
