import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthResult } from '../models';
import { API_URL } from '../api/api-url';
import { AuthStore } from './auth-store';

describe('AuthStore', () => {
  let store: AuthStore;
  let http: HttpTestingController;

  const result: AuthResult = {
    token: 'jwt',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    user: { id: '1', email: 'edson@nossosabor.dev', displayName: 'Edson', avatarUrl: null },
  };

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: API_URL, useValue: 'http://api' },
      ],
    });
    store = TestBed.inject(AuthStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('começa deslogado', () => {
    expect(store.isAuthenticated()).toBe(false);
  });

  it('guarda a sessão após o login', () => {
    store.login('edson@nossosabor.dev', 'senha').subscribe();
    http.expectOne('http://api/api/auth/login').flush(result);

    expect(store.isAuthenticated()).toBe(true);
    expect(store.user()?.displayName).toBe('Edson');
    expect(localStorage.getItem('nosso-sabor.session')).toContain('jwt');
  });

  it('limpa a sessão no logout', () => {
    store.login('edson@nossosabor.dev', 'senha').subscribe();
    http.expectOne('http://api/api/auth/login').flush(result);

    store.logout(null);

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('nosso-sabor.session')).toBeNull();
  });
});
