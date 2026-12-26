import { expect, Page, test as base } from '@playwright/test';
import { SAMPLE_API_URL, sampleResponse, sampleRestaurants } from '../scripts/sample-api.mjs';

export const [cafe, lanche, festa] = sampleRestaurants;
export { expect, SAMPLE_API_URL };

const PIXEL = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==',
  'base64',
);

/** Liga as leituras da API de exemplo. Sem isto, a API está fora do ar. */
export async function mockApi(page: Page, user: object = session.user): Promise<void> {
  await page.route(`${SAMPLE_API_URL}/api/**`, (route) => {
    const url = new URL(route.request().url());
    const body = url.pathname === '/api/auth/me' ? user : sampleResponse(url);
    return route.fulfill(
      body ? { json: body } : { status: 404, json: { title: 'Não encontrado.' } },
    );
  });
}

export const session = {
  token: 'token-atual',
  expiresAt: '2099-01-01T00:00:00Z',
  user: {
    id: 'autor-ana',
    email: 'ana@exemplo.com',
    emailConfirmed: true,
    displayName: 'Ana',
    role: 'admin',
    avatarUrl: null,
    title: null,
    bio: null,
    favoriteCuisine: null,
    favoriteDish: null,
    instagramUrl: null,
  },
};

export const userWithRole = (role: string) => ({ ...session.user, role });

/** Abre o site já com uma sessão; sem dizer de quem, a de um autor. */
export async function signIn(page: Page, user: object = session.user): Promise<void> {
  await page.addInitScript(
    (value) => {
      // Roda a cada página aberta: só a primeira entra, para não desfazer o "sair".
      if (sessionStorage.getItem('signed-in')) return;
      sessionStorage.setItem('signed-in', 'true');
      localStorage.setItem('nosso-sabor.session', value);
    },
    JSON.stringify({ ...session, user }),
  );
}

interface Fixtures {
  /** Erros do console, inclusive de hidratação e de bloqueio pela CSP. */
  consoleErrors: string[];
}

export const test = base.extend<Fixtures>({
  page: async ({ page }, use) => {
    // Sem animações: o axe mediria o contraste no meio da transição.
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await page.route(`${SAMPLE_API_URL}/**`, (route) => route.abort());
    for (const photos of ['https://res.cloudinary.com/**', `${SAMPLE_API_URL}/seed/**`]) {
      await page.route(photos, (route) => route.fulfill({ body: PIXEL, contentType: 'image/png' }));
    }
    await use(page);
  },
  consoleErrors: async ({ page }, use) => {
    const errors: string[] = [];
    page.on('console', (message) => {
      if (message.type() === 'error') errors.push(message.text());
    });
    page.on('pageerror', (error) => errors.push(error.message));
    await use(errors);
  },
});
