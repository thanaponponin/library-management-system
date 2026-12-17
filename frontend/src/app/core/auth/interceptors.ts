import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiError } from '../api/api-error';
import { ToastService } from '../ui/toast.service';
import { AuthStore } from './auth.store';

/** Attaches the bearer token to API calls only (never to third-party URLs). */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = inject(AuthStore).token();
  if (!token || !req.url.startsWith(environment.apiUrl)) return next(req);
  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};

/**
 * Converts every HTTP failure into an ApiError. Cross-cutting failures (session expired,
 * network down, server error, forbidden) are handled here once; screens only deal with
 * the errors that belong to them (validation, business rules).
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthStore);
  const toast = inject(ToastService);

  return next(req).pipe(
    catchError((response: unknown) => {
      if (!(response instanceof HttpErrorResponse)) return throwError(() => response);
      const error = ApiError.from(response);
      const isLogin = req.url.endsWith('/auth/login');

      if (error.status === 401 && !isLogin && auth.isAuthenticated()) {
        auth.logout('expired');
      } else if (error.status === 0 || error.status >= 500 || error.status === 429) {
        toast.error(error.message);
      } else if (error.status === 403) {
        toast.error('You do not have permission to do that.');
      }
      return throwError(() => error);
    }),
  );
};
