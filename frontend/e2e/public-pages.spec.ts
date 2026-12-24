import AxeBuilder from '@axe-core/playwright';
import { expect, Page, test } from '@playwright/test';

const restaurant = {
  id: '11111111-1111-1111-1111-111111111111',
  slug: 'cobbos-cafe',
  name: 'Cobbos Café',
  summary: 'Doces, cafés e um ambiente aconchegante.',
  cuisine: 'Cafeteria',
  city: 'Uberaba',
  priceLevel: 2,
  coverImageUrl: null,
  visitedOn: '2026-10-01',
  averageRating: 4,
  reviewCount: 1,
};

const stats = {
  restaurantCount: 1,
  reviewedCount: 1,
  reviewCount: 1,
  averageRating: 4,
  favoriteCuisine: 'Cafeteria',
  cities: ['Uberaba'],
};

async function mockApi(page: Page): Promise<void> {
  await page.route('**/api/stats', (route) => route.fulfill({ json: stats }));
  await page.route('**/api/restaurants/cuisines', (route) =>
    route.fulfill({ json: ['Cafeteria'] }),
  );
  await page.route('**/api/restaurants?*', (route) =>
    route.fulfill({ json: { items: [restaurant], total: 1, page: 1, pageSize: 12 } }),
  );
}

test.beforeEach(async ({ page }) => {
  // Sem animações: o axe mediria o contraste no meio da transição.
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await mockApi(page);
});

test('lista os restaurantes que vêm da API', async ({ page }) => {
  await page.goto('/restaurantes');

  await expect(page.getByText(restaurant.name).first()).toBeVisible();
});

test('leva visitantes sem login do painel para a tela de entrar', async ({ page }) => {
  await page.goto('/painel');

  await expect(page).toHaveURL(/\/entrar/);
});

for (const path of ['/', '/restaurantes', '/sobre', '/contato', '/entrar']) {
  test(`${path} não tem problemas de acessibilidade WCAG A/AA`, async ({ page }) => {
    await page.goto(path);
    await expect(page.locator('h1').first()).toBeVisible();

    const { violations } = await new AxeBuilder({ page })
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
      .analyze();

    expect(violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' | ')}`)).toEqual(
      [],
    );
  });
}
