import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';

const withToken = (request: HttpRequest<unknown>, token: string | null) =>
  token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;

// Runs for EVERY HTTP request: adds "Authorization: Bearer <token>".
// A 401 = the access token expired -> get a new one with the refresh token, then RETRY the request once.
// The user notices nothing. Only if the refresh fails too -> back to the login page.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthService);
  const isAuthCall = request.url.startsWith('/api/auth/login') || request.url.startsWith('/api/auth/refresh')
    || request.url.startsWith('/api/auth/logout') || request.url.includes('-password');

  return next(withToken(request, auth.token())).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status !== 401 || isAuthCall) return throwError(() => error);

      return from(auth.refresh()).pipe(
        switchMap(newToken => {
          if (!newToken) {
            auth.logout();
            return throwError(() => error);
          }
          return next(withToken(request, newToken)); // retry with the new token
        }));
    }));
};
