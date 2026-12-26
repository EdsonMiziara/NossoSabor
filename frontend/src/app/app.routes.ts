import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth-guard';

const TITLE = 'Nosso Sabor';

/** Todas as páginas são carregadas sob demanda (lazy loading). */
export const routes: Routes = [
  {
    path: '',
    title: `${TITLE} · Avaliações de restaurantes em Uberaba`,
    loadComponent: () => import('./features/home/home-page').then((m) => m.HomePage),
  },
  {
    path: 'restaurantes',
    title: `Restaurantes · ${TITLE}`,
    loadComponent: () =>
      import('./features/restaurants/list/restaurant-list-page').then((m) => m.RestaurantListPage),
  },
  {
    path: 'restaurantes/:slug',
    title: `Restaurante · ${TITLE}`,
    loadComponent: () =>
      import('./features/restaurants/detail/restaurant-detail-page').then(
        (m) => m.RestaurantDetailPage,
      ),
  },
  {
    path: 'sobre',
    title: `Sobre nós · ${TITLE}`,
    loadComponent: () => import('./features/about/about-page').then((m) => m.AboutPage),
  },
  {
    path: 'contato',
    title: `Contato · ${TITLE}`,
    loadComponent: () => import('./features/contact/contact-page').then((m) => m.ContactPage),
  },
  {
    path: 'entrar',
    title: `Entrar · ${TITLE}`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    path: 'criar-conta',
    title: `Criar conta · ${TITLE}`,
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register-page').then((m) => m.RegisterPage),
  },
  {
    path: 'esqueci-a-senha',
    title: `Esqueci minha senha · ${TITLE}`,
    loadComponent: () =>
      import('./features/auth/forgot-password-page').then((m) => m.ForgotPasswordPage),
  },
  {
    path: 'nova-senha',
    title: `Nova senha · ${TITLE}`,
    loadComponent: () =>
      import('./features/auth/reset-password-page').then((m) => m.ResetPasswordPage),
  },
  {
    path: 'confirmar-email',
    title: `Confirmar e-mail · ${TITLE}`,
    loadComponent: () =>
      import('./features/auth/confirm-email-page').then((m) => m.ConfirmEmailPage),
  },
  {
    path: 'painel',
    canActivate: [authGuard],
    loadChildren: () => import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
  },
  {
    path: '**',
    title: `Página não encontrada · ${TITLE}`,
    loadComponent: () => import('./features/not-found/not-found-page').then((m) => m.NotFoundPage),
  },
];
