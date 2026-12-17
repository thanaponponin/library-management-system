import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthResponse, LoginRequest, RegisterRequest, User } from '../models';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

const STORAGE_KEY = 'lms.session';

/**
 * Single source of truth for "who is signed in". State lives in a signal; the session is
 * persisted to localStorage so a page refresh keeps the user signed in until the token expires.
 */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly session = signal<Session | null>(AuthStore.restore());
  private expiryTimer?: ReturnType<typeof setTimeout>;

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);
  readonly isLibrarian = computed(() => this.user()?.role === 'Librarian');

  constructor() {
    effect(() => {
      const session = this.session();
      if (session) localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
      else localStorage.removeItem(STORAGE_KEY);
      this.scheduleExpiry(session);
    });
  }

  login(request: LoginRequest): Observable<User> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/auth/login`, request).pipe(
      tap((r) => this.start(r)),
      map((r) => r.user),
    );
  }

  register(request: RegisterRequest): Observable<User> {
    return this.http.post<AuthResponse>(`${environment.apiUrl}/auth/register`, request).pipe(
      tap((r) => this.start(r)),
      map((r) => r.user),
    );
  }

  logout(reason?: 'expired'): void {
    this.session.set(null);
    void this.router.navigate(['/login'], { queryParams: reason ? { reason } : {} });
  }

  private start(response: AuthResponse): void {
    this.session.set({ token: response.accessToken, expiresAt: response.expiresAt, user: response.user });
  }

  private scheduleExpiry(session: Session | null): void {
    clearTimeout(this.expiryTimer);
    if (!session) return;
    const remaining = new Date(session.expiresAt).getTime() - Date.now();
    this.expiryTimer = setTimeout(() => this.logout('expired'), Math.max(remaining, 0));
  }

  private static restore(): Session | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const session = JSON.parse(raw) as Session;
      return new Date(session.expiresAt).getTime() > Date.now() ? session : null;
    } catch {
      return null;
    }
  }
}
