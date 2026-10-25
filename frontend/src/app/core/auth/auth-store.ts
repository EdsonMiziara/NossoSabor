import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { API_URL } from '../api/api-url';
import { AuthResult, User } from '../models';

const STORAGE_KEY = 'nosso-sabor.session';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

/** Estado da sessão (signals) + operações de login/logout. */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly apiUrl = inject(API_URL);

  private readonly session = signal<Session | null>(readStoredSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  login(email: string, password: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>(`${this.apiUrl}/api/auth/login`, { email, password })
      .pipe(tap((result) => this.setSession(result)));
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/api/auth/change-password`, {
      currentPassword,
      newPassword,
    });
  }

  logout(redirectTo: string | null = '/'): void {
    this.session.set(null);
    safeStorage(() => localStorage.removeItem(STORAGE_KEY));
    if (redirectTo !== null) void this.router.navigateByUrl(redirectTo);
  }

  private setSession({ token, expiresAt, user }: AuthResult): void {
    const session: Session = { token, expiresAt, user };
    this.session.set(session);
    safeStorage(() => localStorage.setItem(STORAGE_KEY, JSON.stringify(session)));
  }
}

function readStoredSession(): Session | null {
  const raw = safeStorage(() => localStorage.getItem(STORAGE_KEY));
  if (!raw) return null;

  try {
    const session = JSON.parse(raw) as Session;
    return new Date(session.expiresAt).getTime() > Date.now() ? session : null;
  } catch {
    return null;
  }
}

/** localStorage pode lançar exceção (modo privado, cookies bloqueados). */
function safeStorage<T>(action: () => T): T | null {
  try {
    return action();
  } catch {
    return null;
  }
}
