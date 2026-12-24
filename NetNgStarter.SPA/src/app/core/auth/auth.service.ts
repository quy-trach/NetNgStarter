import { HttpClient } from '@angular/common/http';
import { Injectable, computed, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  BehaviorSubject,
  EMPTY,
  Observable,
  catchError,
  finalize,
  shareReplay,
  tap,
  throwError,
} from 'rxjs';
import {
  ChangePasswordRequest,
  LoginRequest,
  LoginResponse,
  LogoutRequest,
  RefreshTokenRequest,
} from './auth.models';
import { apiBaseUrl } from '../api-config';
import { CacheService } from '../services/cache.service';

const accessTokenKey = 'app.access-token';
const refreshTokenKey = 'app.refresh-token';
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

  // Deduplicates concurrent 401 refresh attempts into a single in-flight request
  private refreshInFlight$: Observable<LoginResponse> | null = null;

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

  get refreshToken(): string | null {
    return localStorage.getItem(refreshTokenKey);
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${apiBaseUrl}/auth/login`, request).pipe(
      tap((response) => this.persistSession(response)),
    );
  }

  changePassword(request: ChangePasswordRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${apiBaseUrl}/auth/change-password`, request)
      .pipe(tap((response) => this.persistSession(response)));
  }

  refreshSession(): Observable<LoginResponse> {
    if (this.refreshInFlight$) {
      return this.refreshInFlight$;
    }

    const token = this.refreshToken;
    if (!token) {
      return throwError(() => new Error('No refresh token available.'));
    }

    const body: RefreshTokenRequest = { refreshToken: token };
    this.refreshInFlight$ = this.http
      .post<LoginResponse>(`${apiBaseUrl}/auth/refresh`, body)
      .pipe(
        tap((response) => this.persistSession(response)),
        finalize(() => {
          this.refreshInFlight$ = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      );

    return this.refreshInFlight$;
  }

  logout(): void {
    const token = this.refreshToken;
    this.clearSession();
    void this.router.navigateByUrl('/');

    if (token) {
      const body: LogoutRequest = { refreshToken: token };
      this.http
        .post<void>(`${apiBaseUrl}/auth/logout`, body)
        .pipe(catchError(() => EMPTY))
        .subscribe();
    }
  }

  revokeAllSessions(): Observable<void> {
    return this.http.post<void>(`${apiBaseUrl}/auth/revoke-all`, {}).pipe(
      finalize(() => {
        this.clearSession();
        void this.router.navigateByUrl('/');
      }),
    );
  }

  expireSession(): void {
    this.clearSession();
    void this.router.navigateByUrl('/');
  }

  updateDisplayName(displayName: string): void {
    localStorage.setItem(userKey, displayName);
    this.currentUser.update((current) => (current ? { ...current, displayName } : null));
  }

  private persistSession(response: LoginResponse): void {
    localStorage.setItem(accessTokenKey, response.accessToken);
    if (response.refreshToken) {
      localStorage.setItem(refreshTokenKey, response.refreshToken);
    }
    localStorage.setItem(userKey, response.displayName);

    const session: UserSession = {
      userId: this.extractUserIdFromToken(response.accessToken),
      username: this.extractUsernameFromToken(response.accessToken),
      displayName: response.displayName,
      accessToken: response.accessToken,
    };
    this.currentUser.set(session);
    this.authenticationState.next(true);
  }

  private clearSession(): void {
    this.cacheService.clearCache();
    localStorage.removeItem(accessTokenKey);
    localStorage.removeItem(refreshTokenKey);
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
