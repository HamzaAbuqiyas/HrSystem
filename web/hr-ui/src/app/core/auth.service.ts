import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { CurrentUser, TokenResponse } from './models';

const TOKEN_KEY = 'hr.token';

// Holds the JWT and the user read from it. Everything goes through the gateway (/api/...).
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly tokenSignal = signal<string | null>(localStorage.getItem(TOKEN_KEY));

  readonly token = this.tokenSignal.asReadonly();
  readonly user = computed(() => decode(this.tokenSignal()));
  readonly isLoggedIn = computed(() => {
    const user = this.user();
    return !!user && user.exp * 1000 > Date.now();
  });
  readonly isManagerOrAdmin = computed(() => this.hasRole('Manager', 'Admin'));
  readonly isAdmin = computed(() => this.hasRole('Admin'));

  async login(email: string, password: string): Promise<void> {
    const response = await firstValueFrom(
      this.http.post<TokenResponse>('/api/auth/login', { email, password }));
    localStorage.setItem(TOKEN_KEY, response.accessToken);
    this.tokenSignal.set(response.accessToken);
  }

  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    this.tokenSignal.set(null);
    this.router.navigate(['/login']);
  }

  hasRole(...roles: string[]): boolean {
    return roles.some(role => this.user()?.roles.includes(role) ?? false);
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
