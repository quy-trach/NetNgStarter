import {
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { EMPTY, catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from './auth.service';
import { ToastNotificationService } from '../feedback/toast-notification.service';

const IS_RETRY_REQUEST = new HttpContextToken<boolean>(() => false);

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const authService = inject(AuthService);
  const toast = inject(ToastNotificationService);
  const token = authService.accessToken;

  const isAuthEndpoint =
    request.url.includes('/auth/login') ||
    request.url.includes('/auth/refresh') ||
    request.url.includes('/auth/logout');

  const authReq =
    token && !isAuthEndpoint
      ? request.clone({
          setHeaders: { Authorization: `Bearer ${token}` },
        })
      : request;

  return next(authReq).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        // Let login/refresh/logout endpoints handle their own 401 errors directly
        if (isAuthEndpoint) {
          return throwError(() => error);
        }

        const alreadyRetried = request.context.get(IS_RETRY_REQUEST);

        // Attempt silent token refresh once when a refresh token is available
        if (!alreadyRetried && authService.refreshToken) {
          return authService.refreshSession().pipe(
            switchMap((response) => {
              const retriedReq = request.clone({
                setHeaders: { Authorization: `Bearer ${response.accessToken}` },
                context: request.context.set(IS_RETRY_REQUEST, true),
              });
              return next(retriedReq);
            }),
            catchError(() => {
              if (authService.isAuthenticated) {
                authService.expireSession();
                toast.clearAll();
                toast.error('auth.sessionExpired');
              }
              return EMPTY;
            }),
          );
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
