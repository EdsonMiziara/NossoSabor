import { cafe, expect, mockApi, SAMPLE_API_URL, session, signIn, test } from './fixtures';

const EDIT_PATH = `/painel/restaurantes/${cafe.slug}/editar`;

test.beforeEach(async ({ page }) => {
  await signIn(page);
  await mockApi(page);
});

test('sair encerra as sessões na API', async ({ page, isMobile }) => {
  await page.route(`${SAMPLE_API_URL}/api/auth/logout`, (route) => route.fulfill({ status: 204 }));
  await page.goto('/painel');
  if (isMobile) await page.getByRole('button', { name: 'Abrir menu' }).click();

  const logout = page.waitForRequest(`${SAMPLE_API_URL}/api/auth/logout`);
  await page.getByRole('button', { name: 'Sair' }).click();

  expect((await logout).headers()['authorization']).toBe(`Bearer ${session.token}`);
  await expect(page.getByText('Você saiu em todos os aparelhos.')).toBeVisible();
  await page.goto('/painel');
  await expect(page).toHaveURL(/\/entrar/);
});

test('trocar a senha mantém o autor conectado, com o token novo', async ({ page }) => {
  await page.route(`${SAMPLE_API_URL}/api/auth/change-password`, (route) =>
    route.fulfill({ json: { ...session, token: 'token-novo' } }),
  );
  await page.goto('/painel/conta');
  await page.getByLabel('Senha atual').fill('senha-antiga');
  await page.getByLabel('Nova senha', { exact: true }).fill('senha-nova-1');
  await page.getByLabel('Confirmar nova senha').fill('senha-nova-1');
  await page.getByRole('button', { name: 'Alterar senha' }).click();
  await expect(page.getByText('Senha alterada!')).toBeVisible();

  const nextRead = page.waitForRequest(`${SAMPLE_API_URL}/api/stats`);
  await page.getByRole('link', { name: 'Painel', exact: true }).click();
  expect((await nextRead).headers()['authorization']).toBe('Bearer token-novo');
});

test('editar devolve à API as coordenadas recebidas', async ({ page }) => {
  await page.goto(EDIT_PATH);
  await expect(page.getByLabel('Nome *')).toHaveValue(cafe.name);

  const update = page.waitForRequest((request) => request.method() === 'PUT');
  await page.getByRole('button', { name: 'Salvar alterações' }).click();

  expect((await update).postDataJSON()).toMatchObject({
    latitude: cafe.latitude,
    longitude: cafe.longitude,
  });
});

test('a foto é enviada menor e sem a localização', async ({ page }) => {
  await page.route(`${SAMPLE_API_URL}/api/uploads/images`, (route) =>
    route.fulfill({ json: { url: cafe.coverImageUrl } }),
  );
  await page.goto('/painel/restaurantes/novo');
  const photo = await page.evaluate(async () => {
    const canvas = document.createElement('canvas');
    [canvas.width, canvas.height] = [3000, 2000];
    canvas.getContext('2d')!.fillRect(0, 0, 3000, 2000);
    return canvas.toDataURL('image/jpeg').split(',')[1];
  });

  const upload = page.waitForRequest(`${SAMPLE_API_URL}/api/uploads/images`);
  await page.locator('input[type=file]').setInputFiles({
    name: 'IMG_1234.jpg',
    mimeType: 'image/jpeg',
    buffer: withExif(Buffer.from(photo, 'base64')),
  });
  const body = (await upload).postDataBuffer()!;

  expect(body.includes('GPS-SECRETO')).toBe(false);
  expect(body.includes('IMG_1234')).toBe(false);
  expect(jpegSize(body)).toEqual({ width: 1600, height: 1067 });
  await expect(page.getByAltText('Foto de capa')).toBeVisible();
});

test('recusa um arquivo que só finge ser foto', async ({ page }) => {
  await page.goto('/painel/restaurantes/novo');
  await page.locator('input[type=file]').setInputFiles({
    name: 'foto.jpg',
    mimeType: 'image/jpeg',
    buffer: Buffer.from('<script>alert(1)</script>'),
  });

  await expect(page.getByRole('alert')).toHaveText(
    'Não conseguimos abrir esse arquivo como imagem.',
  );
});

test('mostra a mensagem da API quando o serviço de fotos falha', async ({ page }) => {
  const title = 'O serviço de fotos não respondeu. Tente de novo.';
  await page.route(`${SAMPLE_API_URL}/api/uploads/images`, (route) =>
    route.fulfill({ status: 503, json: { title } }),
  );
  await page.goto('/painel/restaurantes/novo');
  await page.locator('input[type=file]').setInputFiles('public/favicon.png');

  await expect(page.getByRole('alert')).toHaveText(title);
});

/** Insere um bloco de metadados (APP1) logo no começo do JPEG. */
function withExif(jpeg: Buffer): Buffer {
  const metadata = Buffer.from('Exif\0\0GPS-SECRETO');
  const header = Buffer.from([0xff, 0xe1, 0, metadata.length + 2]);
  return Buffer.concat([jpeg.subarray(0, 2), header, metadata, jpeg.subarray(2)]);
}

/** Lê a largura e a altura no bloco SOF0 do JPEG. */
function jpegSize(data: Buffer): { width: number; height: number } {
  const frame = data.indexOf(Buffer.from([0xff, 0xc0]));
  return { height: data.readUInt16BE(frame + 5), width: data.readUInt16BE(frame + 7) };
}
