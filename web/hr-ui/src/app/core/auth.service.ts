import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { CurrentUser, TokenResponse } from './models';

const TOKEN_KEY = 'hr.token';
const REFRESH_KEY = 'hr.refresh';

// Holds the JWT (short: 15 min) + the refresh token (long: 7 days). Everything goes through the gateway (/api/...).
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(TOKEN_KEY));
  private refreshing: Promise<string | null> | null = null;

  readonly token = this.tokenSignal.asReadonly();
  readonly user = computed(() => decode(this.tokenSignal()));
  // Logged in = a valid access token, OR an expired one that we can still refresh.
  readonly isLoggedIn = computed(() => {
    const user = this.user();
    return !!user && (user.exp * 1000 > Date.now() || !!localStorage.getItem(REFRESH_KEY));
  });
  readonly isManagerOrAdmin = computed(() => this.hasRole('Manager', 'Admin'));
  readonly isAdmin = computed(() => this.hasRole('Admin'));

  // Password reset (no login needed). forgotPassword always "succeeds": the API never says if the email exists.
  async forgotPassword(email: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/forgot-password', { email }));
  }

  async resetPassword(email: string, token: string, newPassword: string): Promise<void> {
    await firstValueFrom(this.http.post('/api/auth/reset-password', { email, token, newPassword }));
  }

  async login(email: string, password: string): Promise<void> {
    this.store(await firstValueFrom(this.http.post<TokenResponse>('/api/auth/login', { email, password })));
  }

  // Called by the interceptor after a 401. If 5 requests fail at the same time, they all wait for
  // ONE refresh call (a refresh token works only once: a second call would look like a stolen token).
  refresh(): Promise<string | null> {
    this.refreshing ??= this.doRefresh().finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  logout(): void {
    const refreshToken = localStorage.getItem(REFRESH_KEY);
    if (refreshToken) {
      // Tell the server to kill the refresh token (fire and forget).
      this.http.post('/api/auth/logout', { refreshToken }).subscribe({ error: () => {} });
    }
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(REFRESH_KEY);
    this.tokenSignal.set(null);
    this.router.navigate(['/login']);
  }

  hasRole(...roles: string[]): boolean {
    return roles.some(role => this.user()?.roles.includes(role) ?? false);
  }

  private async doRefresh(): Promise<string | null> {
    const refreshToken = localStorage.getItem(REFRESH_KEY);
    if (!refreshToken) return null;
    try {
      const response = await firstValueFrom(this.http.post<TokenResponse>('/api/auth/refresh', { refreshToken }));
      this.store(response);
      return response.accessToken;
    } catch {
      return null;
    }
  }

  private store(response: TokenResponse) {
    localStorage.setItem(TOKEN_KEY, response.accessToken);
    localStorage.setItem(REFRESH_KEY, response.refreshToken);
    this.tokenSignal.set(response.accessToken);
  }
}

// A JWT is "header.payload.signature". The payload is base64url JSON: we only READ it here.
// (The server checks the signature; the browser never needs the secret key.)
function decode(token: string | null): CurrentUser | null {
  if (!token) return null;
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    const role = payload.role;
    return {
      sub: payload.sub,
      email: payload.email,
      roles: Array.isArray(role) ? role : role ? [role] : [],
      employeeId: payload.employee_id ?? null,
      exp: payload.exp,
    };
  } catch {
    return null;
  }
}
