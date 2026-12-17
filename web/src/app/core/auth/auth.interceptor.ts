import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from '@core/auth/auth.service';

/** Calls that carry no access token (and must never trigger a refresh themselves). */
const ANONYMOUS = /\/api\/auth\/(login|register|refresh|logout)$/;

/** Adds the bearer token to API calls and, on a 401, rotates the tokens once and retries. */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.includes('/api/') || ANONYMOUS.test(request.url)) {
    return next(request);
  }

  const auth = inject(AuthService);

  return from(auth.getAccessToken()).pipe(
    switchMap((token) => next(withToken(request, token))),
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401 || !auth.isLoggedIn()) {
        return throwError(() => error);
      }
      return from(auth.refresh()).pipe(
        switchMap((refreshed) => {
          if (!refreshed) {
            void auth.expire();
            return throwError(() => error);
          }
          return from(auth.getAccessToken()).pipe(
            switchMap((token) => next(withToken(request, token))),
          );
        }),
      );
    }),
  );
};

function withToken(request: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  return token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;
}
