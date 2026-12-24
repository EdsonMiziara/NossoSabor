import { inject } from '@angular/core';
import { PrerenderFallback, RenderMode, ServerRoute } from '@angular/ssr';
import { firstValueFrom, map } from 'rxjs';
import { RestaurantsApi } from './core/api/restaurants-api';

/** As páginas públicas viram HTML no build. Login, painel e o resto são montados no navegador. */
export const serverRoutes: ServerRoute[] = [
  { path: '', renderMode: RenderMode.Prerender },
  { path: 'restaurantes', renderMode: RenderMode.Prerender },
  {
    path: 'restaurantes/:slug',
    renderMode: RenderMode.Prerender,
    // Um restaurante cadastrado depois do build abre no navegador, direto da API.
    fallback: PrerenderFallback.Client,
    getPrerenderParams: () =>
      firstValueFrom(
        inject(RestaurantsApi)
          .listAll()
          .pipe(map((restaurants) => restaurants.map(({ slug }) => ({ slug })))),
      ),
  },
  { path: 'sobre', renderMode: RenderMode.Prerender },
  { path: 'contato', renderMode: RenderMode.Prerender },
  { path: '**', renderMode: RenderMode.Client },
];
