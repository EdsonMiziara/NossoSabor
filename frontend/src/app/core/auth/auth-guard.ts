import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthStore } from './auth-store';

/** Só quem está logado passa. O que cada um pode fazer fica com o permissionGuard. */
export const authGuard: CanActivateFn = (_route, state) => {
  if (inject(AuthStore).isAuthenticated()) return true;

  return inject(Router).createUrlTree(['/entrar'], { queryParams: { returnUrl: state.url } });
};

/** Quem já está logado não precisa ver as telas de entrar e de criar conta. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthStore);
  return auth.isAuthenticated() ? inject(Router).createUrlTree([auth.homePath()]) : true;
};

type Permission = 'canEditRestaurants' | 'canPublish' | 'canManageAccounts';

/** Antes de barrar, pergunta à API se a permissão mudou. Quem não pode vai para a própria conta. */
export function permissionGuard(permission: Permission): CanActivateFn {
  return () => {
    const auth = inject(AuthStore);
    if (auth[permission]()) return true;

    const accountPage = inject(Router).createUrlTree(['/painel/conta']);
    return auth.refreshUser().pipe(map(() => auth[permission]() || accountPage));
  };
}
