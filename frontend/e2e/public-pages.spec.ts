import AxeBuilder from '@axe-core/playwright';
import { cafe, expect, festa, lanche, mockApi, SAMPLE_API_URL, signIn, test } from './fixtures';

const CAFE_PATH = `/restaurantes/${cafe.slug}`;

/** Cada página pública e um texto dela que vem da API ou do próprio site. */
const PAGES = [
  { path: '/', text: cafe.name },
  { path: '/restaurantes', text: lanche.name },
  { path: CAFE_PATH, text: 'O bolo de cenoura parece o da minha avó.' },
  { path: '/sobre', text: 'O que cada nota significa' },
  { path: '/contato', text: 'Mande um e-mail' },
];

for (const { path, text } of PAGES) {
  test(`${path} abre com o conteúdo mesmo com a API fora do ar`, async ({
    page,
    consoleErrors,
  }) => {
    await page.goto(path);
    await page.waitForLoadState('networkidle');

    await expect(page.getByText(text).first()).toBeVisible();
    expect(consoleErrors).toEqual([]);
  });
}

for (const colorScheme of ['light', 'dark'] as const) {
  for (const path of [
    ...PAGES.map((p) => p.path),
    `/restaurantes/${festa.slug}`,
    '/entrar',
    '/criar-conta',
    '/esqueci-a-senha',
    '/nova-senha#codigo',
    '/confirmar-email#codigo',
  ]) {
    test(`${path} segue as regras de acessibilidade WCAG A/AA (${colorScheme})`, async ({
      page,
    }) => {
      await page.emulateMedia({ colorScheme });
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
}

test('abre pela API um restaurante cadastrado depois do build', async ({ page, consoleErrors }) => {
  const novo = { ...cafe, slug: 'novo', name: 'Restaurante Novo' };
  await page.route(`${SAMPLE_API_URL}/api/restaurants/novo`, (route) =>
    route.fulfill({ json: novo }),
  );
  await page.goto('/restaurantes/novo');

  await expect(page.getByRole('heading', { name: novo.name })).toBeVisible();
  await expect(page).toHaveTitle('Restaurante Novo · Nosso Sabor');
  expect(consoleErrors).toEqual([]);
});

test('aplica os filtros que vêm na URL', async ({ page, consoleErrors }) => {
  await mockApi(page);
  await page.goto('/restaurantes?culinaria=Hamburgueria');

  await expect(page.getByRole('heading', { name: lanche.name })).toBeVisible();
  await expect(page.getByRole('heading', { name: cafe.name })).toBeHidden();
  expect(consoleErrors).toEqual([]);
});

test('mostra as opções do autor nas páginas prontas', async ({ page, consoleErrors }) => {
  await signIn(page);
  await mockApi(page);
  await page.goto(CAFE_PATH);

  await expect(page.getByRole('link', { name: 'Editar minha avaliação' })).toBeVisible();
  await expect(page.getByRole('heading', { name: cafe.name })).toHaveCount(1);
  expect(consoleErrors).toEqual([]);
});

test('leva visitantes sem login do painel para a tela de entrar', async ({ page }) => {
  await page.goto('/painel');

  await expect(page).toHaveURL(/\/entrar/);
});

test('o menu do celular ocupa a tela toda mesmo com a página rolada', async ({
  page,
  isMobile,
}) => {
  test.skip(!isMobile, 'No computador o menu fica sempre visível');
  await page.goto('/');
  await page.evaluate(() => scrollTo(0, 600));
  await expect(page.locator('app-header')).toHaveClass(/scrolled/);
  expect(await page.evaluate(() => innerWidth)).toBe(page.viewportSize()!.width);

  await page.getByRole('button', { name: 'Abrir menu' }).click();
  const menu = page.getByRole('navigation', { name: 'Principal' });
  await expect(menu.getByRole('link', { name: 'Entrar' })).toBeInViewport();
  expect((await menu.boundingBox())!.height).toBe(page.viewportSize()!.height);
});

test('baixa a foto do cartão no tamanho da tela', async ({ page, isMobile }) => {
  test.skip(!isMobile, 'O limite de 800 px vale para o celular');
  const widths: number[] = [];
  page.on('request', (request) => {
    const width = /res\.cloudinary\.com.*\bw_(\d+)/.exec(request.url())?.[1];
    if (width) widths.push(Number(width));
  });
  await page.goto('/restaurantes');
  await page.waitForLoadState('networkidle');

  expect(widths.length).toBeGreaterThan(0);
  expect(Math.max(...widths)).toBeLessThanOrEqual(800);
});

test('mostra todos os ícones como desenho, e não como palavra', async ({ page }) => {
  for (const { path } of PAGES) {
    await page.goto(path);
    await page.evaluate(() => document.fonts.ready);
    const words = await page.locator('.icon:visible').evaluateAll((icons) =>
      icons
        .filter((icon) => {
          const text = document.createRange();
          text.selectNodeContents(icon);
          return (
            text.getBoundingClientRect().width > parseFloat(getComputedStyle(icon).fontSize) * 1.2
          );
        })
        .map((icon) => icon.textContent),
    );
    expect(words, path).toEqual([]);
  }
});

test('mostra as duas opiniões lado a lado no computador e empilhadas no celular', async ({
  page,
  isMobile,
}) => {
  await page.goto(CAFE_PATH);
  const [first, second] = await Promise.all(
    [0, 1].map((index) => page.locator('.review').nth(index).boundingBox()),
  );

  if (isMobile) expect(second!.y).toBeGreaterThan(first!.y + first!.height);
  else expect(second!.y).toBe(first!.y);
});

test('mostra a média, a avaliação dos dois, o tipo de visita e quem adicionou', async ({
  page,
}) => {
  await page.goto(CAFE_PATH);
  for (const text of [
    'Nota do casal',
    'Média das 2 notas',
    'Virou o nosso café de domingo.',
    'Visitamos em',
    'Adicionado por Ana',
  ]) {
    await expect(page.getByText(text)).toBeVisible();
  }

  await page.goto(`/restaurantes/${lanche.slug}`);
  for (const text of ['Nota de Ana', 'Pedimos em', 'Adicionado por Beto']) {
    await expect(page.getByText(text)).toBeVisible();
  }
  await expect(page.getByText('Avaliação dos dois')).toHaveCount(0);

  await page.goto(`/restaurantes/${festa.slug}`);
  await expect(page.getByText('Adicionado por')).toHaveCount(0);
});

test('uma opinião sozinha ocupa toda a largura', async ({ page }) => {
  await page.goto(`/restaurantes/${lanche.slug}`);
  const review = await page.locator('.review').boundingBox();
  const content = await page.locator('.reviews').boundingBox();

  expect(review!.width).toBe(content!.width);
});

test('traz no HTML os dados da prévia do WhatsApp', async ({ request }) => {
  const html = await (await request.get(CAFE_PATH)).text();

  expect(html).toContain(`<meta property="og:title" content="${cafe.name} · Nosso Sabor">`);
  expect(html).toContain(`<meta property="og:description" content="${cafe.summary}">`);
  expect(html).toMatch(/property="og:image" content="https:\/\/res\.cloudinary\.com\/[^"]+w_1200/);
});

test('o sitemap lista as páginas públicas e nenhuma do painel', async ({ request }) => {
  const sitemap = await (await request.get('/sitemap.xml')).text();
  const paths = [...sitemap.matchAll(/<loc>https:\/\/[^/]+([^<]*)<\/loc>/g)].map(
    ([, path]) => path,
  );

  expect(paths.sort()).toEqual(
    [
      ...PAGES.map((p) => p.path),
      `/restaurantes/${lanche.slug}`,
      `/restaurantes/${festa.slug}`,
    ].sort(),
  );
});
