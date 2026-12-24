import { HttpClient, HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { API_URL } from '../api/api-url';
import { AuthResult, User } from '../models';

const STORAGE_KEY = 'nosso-sabor.session';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

/** Estado da sessão (signals) e as operações de entrar, sair e trocar a senha. */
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

  changePassword(currentPassword: string, newPassword: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>(`${this.apiUrl}/api/auth/change-password`, { currentPassword, newPassword })
      .pipe(tap((result) => this.setSession(result)));
  }

  /**
   * Sai deste aparelho na hora e pede à API para encerrar as sessões em todos os outros.
   * Emite false se a API não confirmou.
   */
  logout(): Observable<boolean> {
    const headers = { Authorization: `Bearer ${this.token()}` };
    this.clearSession();
    void this.router.navigateByUrl('/');

    return this.http.post<void>(`${this.apiUrl}/api/auth/logout`, null, { headers }).pipe(
      map(() => true),
      // 401: a sessão já estava encerrada.
      catchError((error: HttpErrorResponse) => of(error.status === HttpStatusCode.Unauthorized)),
    );
  }

  /** Esquece a sessão só neste aparelho. */
  clearSession(): void {
    this.session.set(null);
    safeStorage(() => localStorage.removeItem(STORAGE_KEY));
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
