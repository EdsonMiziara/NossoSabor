import {
  HttpInterceptorFn,
  provideHttpClient,
  withFetch,
  withInterceptors,
} from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  makeStateKey,
  mergeApplicationConfig,
  TransferState,
} from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { tap } from 'rxjs';
import { appConfig } from './app.config';
import { serverRoutes } from './app.routes.server';

const FAILED_REQUEST = makeStateKey<string>('failed-request');

/**
 * Uma falha na API viraria uma página pronta com mensagem de erro.
 * Esta marca vai no HTML para o scripts/build-site.mjs recusar o build.
 */
const markFailedRequests: HttpInterceptorFn = (request, next) => {
  const state = inject(TransferState);
  return next(request).pipe(tap({ error: () => state.set(FAILED_REQUEST, request.url) }));
};

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    provideHttpClient(withFetch(), withInterceptors([markFailedRequests])),
  ],
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
