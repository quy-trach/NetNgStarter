import { Injectable, inject } from '@angular/core';
import {
  ActivatedRouteSnapshot,
  CanActivateChildFn,
  CanActivateFn,
  CanMatchFn,
  Route,
  Router,
  UrlTree,
} from '@angular/router';
import { Observable, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { AuthService } from '../auth/auth.service';
import { ToastNotificationService } from '../feedback/toast-notification.service';
import { PermissionService } from '../services/2-security/permission.service';
import { PermissionActionType } from '../models/2-security';

@Injectable({
  providedIn: 'root',
})
export class PermissionGuard {
  constructor(
    private readonly authService: AuthService,
    private readonly permissionService: PermissionService,
    private readonly router: Router,
    private readonly toast: ToastNotificationService,
  ) {}

  canActivate(route: ActivatedRouteSnapshot): Observable<boolean | UrlTree> | boolean | UrlTree {
    if (!this.authService.isAuthenticated) {
      return this.router.parseUrl('/');
    }

    if (!this.permissionService.permissionsLoaded()) {
      return this.permissionService.loadMyPermissions().pipe(
        map(() => this.evaluateRoute(route.data)),
        catchError(() => {
          this.toast.error('common.errors.forbidden');
          return of(this.router.parseUrl('/'));
        }),
      );
    }

    return this.evaluateRoute(route.data);
  }

  canActivateChild(childRoute: ActivatedRouteSnapshot): Observable<boolean | UrlTree> | boolean | UrlTree {
    return this.canActivate(childRoute);
  }

  canMatch(route: Route): Observable<boolean> | boolean {
    if (!this.authService.isAuthenticated) {
      return false;
    }

    if (!this.permissionService.permissionsLoaded()) {
      return this.permissionService.loadMyPermissions().pipe(
        map(() => this.evaluateRoute(route.data) === true),
        catchError(() => of(false)),
      );
    }

    return this.evaluateRoute(route.data) === true;
  }

  private evaluateRoute(data?: Record<string, unknown>): boolean | UrlTree {
    if (!data) {
      return true;
    }

    // 1. Check if route strictly requires system administrator access
    if (data['requiresAdmin'] === true) {
      if (!this.permissionService.isSystemAdmin()) {
        this.toast.error('common.errors.forbidden');
        return this.router.parseUrl('/');
      }
    }

    // 2. Check granular function permission (e.g. ['ROOM_MANAGE', 'VIEW'] or 'ROOM_MANAGE')
    const permission = data['permission'] as [string, PermissionActionType?] | string | undefined;
    if (permission) {
      let allowed = false;
      if (Array.isArray(permission)) {
        const [funcCode, action] = permission;
        allowed = this.permissionService.hasPermission(funcCode, action);
      } else {
        allowed = this.permissionService.hasPermission(permission);
      }

      if (!allowed) {
        this.toast.error('common.errors.forbidden');
        return this.router.parseUrl('/');
      }
    }

    return true;
  }
}

export const permissionGuard: CanActivateFn = (route: ActivatedRouteSnapshot) =>
  inject(PermissionGuard).canActivate(route);

export const permissionChildGuard: CanActivateChildFn = (childRoute: ActivatedRouteSnapshot) =>
  inject(PermissionGuard).canActivateChild(childRoute);

export const permissionMatchGuard: CanMatchFn = (route: Route) =>
  inject(PermissionGuard).canMatch(route);
