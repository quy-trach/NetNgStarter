import { HttpClient } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { Router } from '@angular/router';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { LoginRequest, LoginResponse } from './auth.models';
import { apiBaseUrl } from '../api-config';
import { CacheService } from '../services/cache.service';

const accessTokenKey = 'app.access-token';
const userKey = 'app.user';

export interface UserSession {
  userId: number | null;
  username: string;
  displayName: string;
  accessToken: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly authenticationState = new BehaviorSubject<boolean>(this.hasStoredToken());
  readonly authenticationChanges = this.authenticationState.asObservable();

  // Modern Angular Signals state
  readonly currentUser = signal<UserSession | null>(this.parseStoredSession());
  readonly isAuthenticatedSignal = computed(() => !!this.currentUser());

  constructor(
    private readonly http: HttpClient,
    private readonly router: Router,
    private readonly cacheService: CacheService,
  ) {}

  get isAuthenticated(): boolean {
    return !!this.accessToken;
  }

  get currentUserId(): number | null {
    return this.currentUser()?.userId ?? this.extractUserIdFromToken(this.accessToken);
  }

  get currentUsername(): string {
    return this.currentUser()?.username ?? this.extractUsernameFromToken(this.accessToken);
  }

  get displayName(): string {
    return this.currentUser()?.displayName ?? (localStorage.getItem(userKey) ?? '');
  }

  get accessToken(): string | null {
    return localStorage.getItem(accessTokenKey);
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${apiBaseUrl}/auth/login`, request).pipe(
      tap((response) => {
        localStorage.setItem(accessTokenKey, response.accessToken);
        localStorage.setItem(userKey, response.displayName);

        const session: UserSession = {
          userId: this.extractUserIdFromToken(response.accessToken),
          username: this.extractUsernameFromToken(response.accessToken),
          displayName: response.displayName,
          accessToken: response.accessToken,
        };
        this.currentUser.set(session);
        this.authenticationState.next(true);
      }),
    );
  }

  logout(): void {
    this.clearSession();
    void this.router.navigateByUrl('/');
  }

  expireSession(): void {
    this.clearSession();
    void this.router.navigateByUrl('/');
  }

  updateDisplayName(displayName: string): void {
    localStorage.setItem(userKey, displayName);
    this.currentUser.update((current) => (current ? { ...current, displayName } : null));
  }

  private clearSession(): void {
    this.cacheService.clearCache();
    localStorage.removeItem(accessTokenKey);
    localStorage.removeItem(userKey);
    this.currentUser.set(null);
    this.authenticationState.next(false);
  }

  private hasStoredToken(): boolean {
    return !!localStorage.getItem(accessTokenKey);
  }

  private parseStoredSession(): UserSession | null {
    const token = localStorage.getItem(accessTokenKey);
    if (!token) return null;
    return {
      userId: this.extractUserIdFromToken(token),
      username: this.extractUsernameFromToken(token),
      displayName: localStorage.getItem(userKey) ?? '',
      accessToken: token,
    };
  }

  private extractUserIdFromToken(token: string | null): number | null {
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const id = payload.account_id ?? payload.nameid;
      return id ? Number(id) : null;
    } catch {
      return null;
    }
  }

  private extractUsernameFromToken(token: string | null): string {
    if (!token) return '';
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      return payload.unique_name ?? payload.name ?? '';
    } catch {
      return '';
    }
  }
}
