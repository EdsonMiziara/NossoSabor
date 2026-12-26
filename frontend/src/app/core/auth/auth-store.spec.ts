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
    user: {
      id: '1',
      email: 'edson@nossosabor.dev',
      emailConfirmed: true,
      displayName: 'Edson',
      avatarUrl: null,
      role: 'admin',
      title: null,
      bio: null,
      favoriteCuisine: null,
      favoriteDish: null,
      instagramUrl: null,
    },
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

  it('acompanha o papel que a API devolve', () => {
    store.login('edson@nossosabor.dev', 'senha').subscribe();
    http.expectOne('http://api/api/auth/login').flush(result);
    expect([store.canEditRestaurants(), store.canPublish(), store.canManageAccounts()]).toEqual([
      true,
      true,
      false,
    ]);

    store.refreshUser().subscribe();
    http.expectOne('http://api/api/auth/me').flush({ ...result.user, role: 'member' });

    expect(store.canEditRestaurants()).toBe(false);
    expect(store.homePath()).toBe('/');
    expect(store.token()).toBe('jwt');
  });

  it('não reabre a sessão se a resposta chega depois de sair', () => {
    store.login('edson@nossosabor.dev', 'senha').subscribe();
    http.expectOne('http://api/api/auth/login').flush(result);

    store.refreshUser().subscribe();
    store.clearSession();
    http.expectOne('http://api/api/auth/me').flush(result.user);

    expect(store.isAuthenticated()).toBe(false);
  });

  it('sai deste aparelho e encerra as sessões na API', () => {
    store.login('edson@nossosabor.dev', 'senha').subscribe();
    http.expectOne('http://api/api/auth/login').flush(result);

    let confirmed: boolean | undefined;
    store.logout().subscribe((value) => (confirmed = value));

    expect(store.isAuthenticated()).toBe(false);
    expect(localStorage.getItem('nosso-sabor.session')).toBeNull();

    const request = http.expectOne('http://api/api/auth/logout');
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt');
    request.flush(null, { status: 204, statusText: 'No Content' });
    expect(confirmed).toBe(true);
  });

  it('avisa quando a API não confirma o fim das outras sessões', () => {
    let confirmed: boolean | undefined;
    store.logout().subscribe((value) => (confirmed = value));
    http.expectOne('http://api/api/auth/logout').error(new ProgressEvent('error'));

    expect(confirmed).toBe(false);
  });

  it('guarda o token novo ao trocar a senha', () => {
    store.login('edson@nossosabor.dev', 'senha').subscribe();
    http.expectOne('http://api/api/auth/login').flush(result);

    store.changePassword('senha', 'senha-nova').subscribe();
    http.expectOne('http://api/api/auth/change-password').flush({ ...result, token: 'jwt-novo' });

    expect(store.token()).toBe('jwt-novo');
    expect(localStorage.getItem('nosso-sabor.session')).toContain('jwt-novo');
  });
});
