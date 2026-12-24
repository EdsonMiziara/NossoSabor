import { HttpErrorResponse, HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { API_URL } from '../api/api-url';
import { AuthStore } from './auth-store';

/**
 * Anexa o token JWT às chamadas para a nossa API e,
 * se o token expirar (401), encerra a sessão e leva para o login.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const auth = inject(AuthStore);
  const router = inject(Router);
  const token = auth.token();

  if (!token || !request.url.startsWith(inject(API_URL))) return next(request);

  const authorized = request.clone({ setHeaders: { Authorization: `Bearer ${token}` } });

  return next(authorized).pipe(
    catchError((error: unknown) => {
      const unauthorized =
        error instanceof HttpErrorResponse && error.status === HttpStatusCode.Unauthorized;
      // Uma resposta atrasada, de um token já trocado, não pode derrubar a sessão atual.
      if (unauthorized && auth.token() === token) {
        auth.clearSession();
        void router.navigate(['/entrar'], { queryParams: { returnUrl: router.url, expired: 1 } });
      }
      return throwError(() => error);
    }),
  );
};
