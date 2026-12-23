import { Injectable, inject } from '@angular/core';
import { CanActivateFn, CanActivateChildFn, CanMatchFn, Router, UrlTree } from '@angular/router';
import { AuthService } from '../auth/auth.service';

@Injectable({
  providedIn: 'root',
})
export class AuthGuard {
  constructor(
    private readonly authService: AuthService,
    private readonly router: Router,
  ) {}

  canActivate(): boolean | UrlTree {
    if (this.authService.isAuthenticated) {
      return true;
    }
    return this.router.parseUrl('/');
  }

  canActivateChild(): boolean | UrlTree {
    return this.canActivate();
  }

  canMatch(): boolean {
    return this.authService.isAuthenticated;
  }
}

export const authGuard: CanActivateFn = () => inject(AuthGuard).canActivate();
export const authMatchGuard: CanMatchFn = () => inject(AuthGuard).canMatch();
