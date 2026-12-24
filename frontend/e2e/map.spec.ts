import { cafe, expect, lanche, mockApi, test } from './fixtures';

const MAP_STYLE = 'https://tiles.openfreemap.org/styles/positron';
const EMPTY_STYLE = {
  version: 8,
  sources: {
    base: {
      type: 'geojson',
      data: { type: 'FeatureCollection', features: [] },
      attribution: '© OpenStreetMap',
    },
  },
  layers: [
    { id: 'fundo', type: 'background', paint: { 'background-color': '#eee' } },
    { id: 'base', type: 'line', source: 'base' },
  ],
};

test('só baixa o mapa quando ele aparece e leva ao restaurante', async ({
  page,
  consoleErrors,
}) => {
  await mockApi(page);
  let styleRequests = 0;
  await page.route(MAP_STYLE, (route) => {
    styleRequests++;
    return route.fulfill({ json: EMPTY_STYLE });
  });
  await page.goto('/restaurantes');
  await page.waitForLoadState('networkidle');
  expect(styleRequests).toBe(0);

  await page.getByRole('heading', { name: 'No mapa' }).scrollIntoViewIfNeeded();
  await page.mouse.wheel(0, 600);
  const map = page.getByRole('region', { name: 'Mapa dos restaurantes' });
  await expect(map.getByRole('link', { name: lanche.name })).toBeVisible();
  await expect(map.getByText('© OpenStreetMap')).toBeVisible();

  await map.getByRole('link', { name: cafe.name }).click();
  await expect(page).toHaveURL(`/restaurantes/${cafe.slug}`);
  expect(consoleErrors).toEqual([]);
});

test('mantém a lista quando o mapa falha', async ({ page }) => {
  await mockApi(page);
  await page.route(MAP_STYLE, (route) => route.abort());
  await page.goto('/restaurantes');
  await page.getByRole('heading', { name: 'No mapa' }).scrollIntoViewIfNeeded();
  await page.mouse.wheel(0, 600);

  await expect(page.getByText('O mapa não abriu agora')).toBeVisible();
  await expect(page.getByRole('heading', { name: cafe.name })).toBeVisible();
});
