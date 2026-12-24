import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from './auth-store';

/** Só os autores logados entram no painel. */
export const authGuard: CanActivateFn = (_route, state) => {
  if (inject(AuthStore).isAuthenticated()) return true;

  return inject(Router).createUrlTree(['/entrar'], { queryParams: { returnUrl: state.url } });
};

/** Quem já está logado não precisa ver a tela de login. */
export const guestGuard: CanActivateFn = () =>
  inject(AuthStore).isAuthenticated() ? inject(Router).createUrlTree(['/painel']) : true;
