import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';
import { LoginRequest, LoginResponse, RegisterRequest, User } from './auth.models';

export const SESSION_STORAGE_KEY = 'ff.session';

/**
 * Owns the signed-in session. The JWT is kept in localStorage so a page refresh keeps the user
 * signed in. Trade-off: readable by scripts (XSS); an httpOnly cookie would avoid that but needs
 * CSRF protection and a same-site deployment, which is overkill for this demo.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<LoginResponse | null>(readStoredSession());

  readonly user = computed<User | null>(() => this.session()?.user ?? null);

  isAuthenticated(): boolean {
    const session = this.session();
    return session !== null && new Date(session.expiresAt).getTime() > Date.now();
  }

  token(): string | null {
    return this.isAuthenticated() ? this.session()!.accessToken : null;
  }

  login(request: LoginRequest): Observable<User> {
    return this.http.post<LoginResponse>('/api/auth/login', request).pipe(
      tap((session) => this.store(session)),
      map((session) => session.user),
    );
  }

  register(request: RegisterRequest): Observable<User> {
    return this.http.post<User>('/api/auth/register', request);
  }

  logout(options: { returnUrl?: string } = {}): void {
    this.store(null);
    void this.router.navigate(['/login'], {
      queryParams: options.returnUrl ? { returnUrl: options.returnUrl } : {},
    });
  }

  private store(session: LoginResponse | null): void {
    this.session.set(session);
    try {
      if (session) {
        localStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
      } else {
        localStorage.removeItem(SESSION_STORAGE_KEY);
      }
    } catch {
      // Storage can be unavailable (private mode); the in-memory session still works.
    }
  }
}

function readStoredSession(): LoginResponse | null {
  try {
    const raw = localStorage.getItem(SESSION_STORAGE_KEY);
    if (!raw) {
      return null;
    }
    const session = JSON.parse(raw) as LoginResponse;
    return session?.accessToken && session.user ? session : null;
  } catch {
    return null;
  }
}
