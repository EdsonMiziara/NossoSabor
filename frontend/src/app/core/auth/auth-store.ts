import { HttpClient, HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, map, Observable, of, tap } from 'rxjs';
import { API_URL } from '../api/api-url';
import { AuthResult, EmailConfirmation, Profile, User } from '../models';

const STORAGE_KEY = 'nosso-sabor.session';

interface Session {
  token: string;
  expiresAt: string;
  user: User;
}

/** Estado da sessão (signals) e as operações sobre a própria conta. */
@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly apiUrl = inject(API_URL);

  private readonly session = signal<Session | null>(readStoredSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);

  /** Só para mostrar ou esconder opções: quem decide de verdade é a API. */
  private readonly role = computed(() => this.user()?.role);
  readonly canManageAccounts = computed(() => this.role() === 'superAdmin');
  readonly canPublish = computed(() => this.role() === 'admin' || this.canManageAccounts());
  readonly canEditRestaurants = computed(() => this.role() === 'moderator' || this.canPublish());

  /** Para onde vai quem acabou de entrar. */
  readonly homePath = computed(() => (this.canEditRestaurants() ? '/painel' : '/'));

  register(displayName: string, email: string, password: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>(`${this.apiUrl}/api/auth/register`, { displayName, email, password })
      .pipe(tap((result) => this.setSession(result)));
  }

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

  changeEmail(currentPassword: string, newEmail: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>(`${this.apiUrl}/api/auth/change-email`, { currentPassword, newEmail })
      .pipe(tap((result) => this.setSession(result)));
  }

  /** Envia de novo o link de confirmação para quem está logado. */
  resendConfirmation(): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/api/auth/resend-confirmation`, null);
  }

  /** O link pode ser aberto sem login ou com outra conta: a sessão daqui é só atualizada. */
  confirmEmail(code: string): Observable<EmailConfirmation> {
    return this.http
      .post<EmailConfirmation>(`${this.apiUrl}/api/auth/confirm-email`, { code })
      .pipe(
        tap(({ emailChanged }) => {
          // A troca de e-mail encerra as sessões da conta.
          if (emailChanged) this.clearSession();
          else if (this.isAuthenticated()) this.refreshUser().subscribe();
        }),
      );
  }

  forgotPassword(email: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/api/auth/forgot-password`, { email });
  }

  /** A troca encerra todas as sessões da conta, inclusive a deste aparelho. */
  resetPassword(code: string, newPassword: string): Observable<void> {
    return this.http
      .post<void>(`${this.apiUrl}/api/auth/reset-password`, { code, newPassword })
      .pipe(tap(() => this.clearSession()));
  }

  updateProfile(profile: Profile): Observable<User> {
    return this.http
      .put<User>(`${this.apiUrl}/api/auth/me`, profile)
      .pipe(tap((user) => this.setUser(user)));
  }

  /** Busca a conta de novo, porque o papel pode ter mudado. Sem resposta, fica com o que já sabe. */
  refreshUser(): Observable<User | null> {
    return this.http.get<User>(`${this.apiUrl}/api/auth/me`).pipe(
      tap((user) => this.setUser(user)),
      catchError(() => of(this.user())),
    );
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

  private setUser(user: User): void {
    const session = this.session();
    // A resposta pode chegar depois de a pessoa sair ou entrar com outra conta.
    if (session?.user.id === user.id) this.setSession({ ...session, user });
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
    const isCurrent = new Date(session.expiresAt).getTime() > Date.now();
    // Sessões guardadas antes de existirem papéis não dizem o que a pessoa pode fazer.
    return isCurrent && session.user.role ? session : null;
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
