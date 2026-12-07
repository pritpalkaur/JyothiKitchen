import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AuthUser {
  id: string;
  email: string;
  fullName: string;
  roles: string[];
}

interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  user: AuthUser;
}

const api = environment.apiUrl;

/**
 * JWT session. The access token lives only in memory (never localStorage); the refresh token is an
 * HttpOnly cookie the browser sends to /api/v1/auth, so a page reload restores the session via refresh().
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly token = signal<string | null>(null);
  readonly user = signal<AuthUser | null>(null);
  readonly isAdmin = computed(() => this.user()?.roles.includes('Admin') ?? false);

  private refreshing: Promise<boolean> | null = null;
  private restored = false;

  get accessToken(): string | null {
    return this.token();
  }

  async login(email: string, password: string): Promise<void> {
    const res = await firstValueFrom(this.http.post<AuthResponse>(`${api}/auth/login`, { email, password }));
    this.apply(res);
  }

  /** Gets a new access token using the refresh cookie. Concurrent callers share one request. */
  refresh(): Promise<boolean> {
    this.refreshing ??= firstValueFrom(this.http.post<AuthResponse>(`${api}/auth/refresh`, null))
      .then((res) => {
        this.apply(res);
        return true;
      })
      .catch(() => {
        this.clear();
        return false;
      })
      .finally(() => (this.refreshing = null));
    return this.refreshing;
  }

  /** On first use after a page load, try to restore the session from the refresh cookie. */
  async ensureSession(): Promise<boolean> {
    if (this.token()) return true;
    if (this.restored) return false;
    this.restored = true;
    return this.refresh();
  }

  async logout(): Promise<void> {
    try {
      await firstValueFrom(this.http.post(`${api}/auth/logout`, null));
    } catch {
      // Ignore: the local session is cleared regardless.
    }
    this.clear();
    await this.router.navigate(['/admin/login']);
  }

  /** Called when the server rejects us and refresh failed: drop the session and go to sign-in. */
  sessionExpired(): void {
    this.clear();
    void this.router.navigate(['/admin/login'], { queryParams: { returnUrl: this.router.url, expired: 1 } });
  }

  private apply(res: AuthResponse): void {
    this.token.set(res.accessToken);
    this.user.set(res.user);
    this.restored = true;
  }

  private clear(): void {
    this.token.set(null);
    this.user.set(null);
  }
}
