import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { EMPTY, catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ToastNotificationService } from '../feedback/toast-notification.service';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const toast = inject(ToastNotificationService);
  const token = authService.accessToken;

  const authReq = token
    ? request.clone({
        setHeaders: { Authorization: `Bearer ${token}` },
      })
    : request;

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        // Do not suppress 401 for the login endpoint itself so the login form can display invalid credentials
        if (request.url.includes('/auth/login')) {
          return throwError(() => error);
        }

        if (authService.isAuthenticated) {
          authService.expireSession();
          toast.clearAll();
          toast.error('auth.sessionExpired');
        }

        // Complete the stream quietly without error to prevent cascade of duplicate toasts
        return EMPTY;
      }

      return throwError(() => error);
    }),
  );
};
