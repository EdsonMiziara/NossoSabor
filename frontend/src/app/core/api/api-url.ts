import { InjectionToken } from '@angular/core';
import { environment } from '../../../environments/environment';

/** URL base da API (sem barra no final). */
export const API_URL = new InjectionToken<string>('API_URL', {
  providedIn: 'root',
  factory: () => environment.apiUrl.replace(/\/+$/, ''),
});
