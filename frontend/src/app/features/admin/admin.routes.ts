import { Routes } from '@angular/router';

const TITLE = 'Painel · Nosso Sabor';

export const ADMIN_ROUTES: Routes = [
  {
    path: '',
    title: TITLE,
    loadComponent: () => import('./dashboard/dashboard-page').then((m) => m.DashboardPage),
  },
  {
    path: 'restaurantes/novo',
    title: `Novo restaurante · ${TITLE}`,
    loadComponent: () =>
      import('./restaurant-form/restaurant-form-page').then((m) => m.RestaurantFormPage),
  },
  {
    path: 'restaurantes/:slug/editar',
    title: `Editar restaurante · ${TITLE}`,
    loadComponent: () =>
      import('./restaurant-form/restaurant-form-page').then((m) => m.RestaurantFormPage),
  },
  {
    path: 'restaurantes/:slug/avaliar',
    title: `Minha avaliação · ${TITLE}`,
    loadComponent: () => import('./review-form/review-form-page').then((m) => m.ReviewFormPage),
  },
  {
    path: 'conta',
    title: `Minha conta · ${TITLE}`,
    loadComponent: () => import('./account/account-page').then((m) => m.AccountPage),
  },
];
