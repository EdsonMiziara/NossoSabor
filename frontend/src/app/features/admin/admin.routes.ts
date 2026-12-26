import { Routes } from '@angular/router';
import { permissionGuard } from '../../core/auth/auth-guard';

const TITLE = 'Painel · Nosso Sabor';

export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    title: TITLE,
    canActivate: [permissionGuard('canEditRestaurants')],
    loadComponent: () => import('./dashboard/dashboard-page').then((m) => m.DashboardPage),
  },
  {
    path: 'restaurantes/novo',
    title: `Novo restaurante · ${TITLE}`,
    canActivate: [permissionGuard('canEditRestaurants')],
    loadComponent: () =>
      import('./restaurant-form/restaurant-form-page').then((m) => m.RestaurantFormPage),
  },
  {
    path: 'restaurantes/:slug/editar',
    title: `Editar restaurante · ${TITLE}`,
    canActivate: [permissionGuard('canEditRestaurants')],
    loadComponent: () =>
      import('./restaurant-form/restaurant-form-page').then((m) => m.RestaurantFormPage),
  },
  {
    path: 'restaurantes/:slug/avaliar',
    title: `Minha avaliação · ${TITLE}`,
    canActivate: [permissionGuard('canPublish')],
    loadComponent: () => import('./review-form/review-form-page').then((m) => m.ReviewFormPage),
  },
  {
    path: 'restaurantes/:slug/avaliacao-conjunta',
    title: `Avaliação dos dois · ${TITLE}`,
    canActivate: [permissionGuard('canPublish')],
    loadComponent: () =>
      import('./joint-review-form/joint-review-form-page').then((m) => m.JointReviewFormPage),
  },
  {
    path: 'permissoes',
    title: `Contas e permissões · ${TITLE}`,
    canActivate: [permissionGuard('canManageAccounts')],
    loadComponent: () => import('./accounts/accounts-page').then((m) => m.AccountsPage),
  },
  {
    path: 'conta',
    title: 'Minha conta · Nosso Sabor',
    loadComponent: () => import('./account/account-page').then((m) => m.AccountPage),
  },
];
