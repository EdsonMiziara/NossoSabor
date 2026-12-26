import AxeBuilder from '@axe-core/playwright';
import { Page } from '@playwright/test';
import {
  cafe,
  expect,
  mockApi,
  SAMPLE_API_URL,
  session,
  signIn,
  test,
  userWithRole,
} from './fixtures';

const ACCOUNTS_URL = `${SAMPLE_API_URL}/api/accounts`;

const account = (id: string, displayName: string, role: string, isBlocked = false) => ({
  id,
  displayName,
  email: `${id}@exemplo.com`,
  emailConfirmed: id !== 'davi',
  role,
  isBlocked,
  createdAt: '2026-12-01T12:00:00Z',
});

const ACCOUNTS = [
  account('dona', 'Dona', 'superAdmin'),
  account('beto', 'Beto', 'admin'),
  account('caio', 'Caio', 'member'),
  account('davi', 'Davi', 'member', true),
];

async function openAs(page: Page, role: string): Promise<void> {
  await signIn(page, userWithRole(role));
  await mockApi(page, userWithRole(role));
  await page.route(`${ACCOUNTS_URL}?*`, (route) =>
    route.fulfill({ json: { items: ACCOUNTS, total: 4, page: 1, pageSize: 20 } }),
  );
}

test('criar conta entra no site como usuário comum, sem painel', async ({ page, isMobile }) => {
  await mockApi(page, userWithRole('member'));
  await page.route(`${SAMPLE_API_URL}/api/auth/register`, (route) =>
    route.fulfill({ json: { ...session, user: userWithRole('member') } }),
  );
  await page.goto('/entrar');
  await page.getByRole('link', { name: 'Criar conta' }).click();
  await page.getByLabel('Nome').fill('Ana');
  await page.getByLabel('E-mail').fill('ana@exemplo.com');
  await page.getByLabel('Senha', { exact: true }).fill('senha-de-teste');

  const register = page.waitForRequest(`${SAMPLE_API_URL}/api/auth/register`);
  await page.getByRole('button', { name: 'Criar conta' }).click();
  expect((await register).postDataJSON()).toEqual({
    displayName: 'Ana',
    email: 'ana@exemplo.com',
    password: 'senha-de-teste',
  });

  await expect(page.getByText('Conta criada.')).toBeVisible();
  if (isMobile) await page.getByRole('button', { name: 'Abrir menu' }).click();
  await expect(page.getByRole('link', { name: 'Conta de Ana' })).toBeVisible();
  await expect(page.getByRole('link', { name: /Painel/ })).toHaveCount(0);
});

for (const [role, path] of [
  ['member', '/painel'],
  ['member', `/painel/restaurantes/${cafe.slug}/editar`],
  ['moderator', `/painel/restaurantes/${cafe.slug}/avaliar`],
  ['moderator', `/painel/restaurantes/${cafe.slug}/avaliacao-conjunta`],
  ['moderator', '/painel/permissoes'],
  ['admin', '/painel/permissoes'],
]) {
  test(`${role} não abre ${path}`, async ({ page }) => {
    await openAs(page, role);
    await page.goto(path);
    await expect(page).toHaveURL(/\/painel\/conta$/);
  });
}

test('quem acabou de ganhar a permissão entra sem precisar sair', async ({ page }) => {
  await signIn(page, userWithRole('member'));
  await mockApi(page, userWithRole('admin'));
  await page.goto('/painel');
  await expect(page.getByRole('heading', { name: 'Olá, Ana!' })).toBeVisible();
});

test('moderador edita, mas não vê excluir nem avaliar', async ({ page }) => {
  await openAs(page, 'moderator');
  await page.goto('/painel');
  await expect(page.getByRole('link', { name: `Editar ${cafe.name}` })).toBeVisible();
  await expect(page.getByRole('button', { name: `Excluir ${cafe.name}` })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Avaliar' })).toHaveCount(0);
  await expect(page.getByRole('link', { name: 'Contas e permissões' })).toHaveCount(0);
});

test('superadmin muda a permissão depois de confirmar', async ({ page }) => {
  await openAs(page, 'superAdmin');
  await page.route(`${ACCOUNTS_URL}/caio/role`, (route) => route.fulfill({ json: ACCOUNTS[2] }));
  await page.goto('/painel');
  await page.getByRole('link', { name: 'Contas e permissões' }).click();
  const role = page.getByLabel('Permissão de Caio');

  page.once('dialog', (dialog) => dialog.dismiss());
  await role.selectOption('Moderador');
  await expect(role).toHaveValue('member');

  page.once('dialog', (dialog) => dialog.accept());
  const change = page.waitForRequest(`${ACCOUNTS_URL}/caio/role`);
  await role.selectOption('Moderador');
  expect((await change).postDataJSON()).toEqual({ role: 'moderator' });
  await expect(page.getByText('Caio agora é Moderador.')).toBeVisible();

  await expect(page.getByLabel('Permissão de Dona')).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Bloquear Dona' })).toHaveCount(0);
  await expect(page.getByRole('button', { name: 'Desbloquear Davi' })).toBeVisible();
});

test('salvar o perfil envia todos os campos', async ({ page }) => {
  await openAs(page, 'admin');
  await page.route(`${SAMPLE_API_URL}/api/auth/me`, (route) =>
    route.fulfill({
      json:
        route.request().method() === 'PUT'
          ? { ...session.user, ...route.request().postDataJSON() }
          : session.user,
    }),
  );
  await page.goto('/painel/conta');
  await page.getByLabel('Nome *').fill('Ana Maria');
  await page.getByLabel('Título').fill('Fã de doces');
  await page.getByLabel('Biografia').fill('Uma bio.');
  await page.getByLabel('Culinária favorita').fill('Mineira');
  await page.getByLabel('Prato favorito').fill('Pudim');
  await page.getByLabel('Instagram').fill('https://instagram.com/ana');

  const save = page.waitForRequest((request) => request.method() === 'PUT');
  await page.getByRole('button', { name: 'Salvar perfil' }).click();
  expect((await save).postDataJSON()).toEqual({
    avatarUrl: null,
    displayName: 'Ana Maria',
    title: 'Fã de doces',
    bio: 'Uma bio.',
    favoriteCuisine: 'Mineira',
    favoriteDish: 'Pudim',
    instagramUrl: 'https://instagram.com/ana',
  });
  await expect(page.getByRole('heading', { name: 'Ana Maria' })).toBeVisible();
});

test('trocar o e-mail pede a senha e mostra o e-mail novo', async ({ page }) => {
  await openAs(page, 'member');
  const user = { ...userWithRole('member'), email: 'nova@exemplo.com' };
  await page.route(`${SAMPLE_API_URL}/api/auth/change-email`, (route) =>
    route.fulfill({ json: { ...session, user } }),
  );
  await page.goto('/painel/conta');
  await expect(page.getByText('Foto', { exact: true })).toHaveCount(0);
  await page.getByLabel('Novo e-mail').fill('nova@exemplo.com');
  await page.getByRole('button', { name: 'Alterar e-mail' }).click();
  await expect(page.getByText('Informe sua senha.')).toBeVisible();

  await page.getByLabel('Sua senha').fill('senha-de-teste');
  await page.getByRole('button', { name: 'Alterar e-mail' }).click();
  await expect(page.getByText('Agora você entra com nova@exemplo.com.')).toBeVisible();
});

test('com o envio de e-mails ligado, o e-mail só muda depois de abrir o link', async ({ page }) => {
  await openAs(page, 'member');
  await page.route(`${SAMPLE_API_URL}/api/auth/change-email`, (route) =>
    route.fulfill({ json: { ...session, user: userWithRole('member') } }),
  );
  await page.goto('/painel/conta');
  await page.getByLabel('Novo e-mail').fill('nova@exemplo.com');
  await page.getByLabel('Sua senha').fill('senha-de-teste');
  await page.getByRole('button', { name: 'Alterar e-mail' }).click();

  await expect(page.getByText('Enviamos um link para nova@exemplo.com.')).toBeVisible();
  await expect(page.getByText('ana@exemplo.com')).toBeVisible();
});

test('quem não confirmou o e-mail pode pedir outro link', async ({ page }) => {
  const user = { ...userWithRole('member'), emailConfirmed: false };
  await signIn(page, user);
  await mockApi(page, user);
  await page.route(`${SAMPLE_API_URL}/api/auth/resend-confirmation`, (route) =>
    route.fulfill({ status: 204 }),
  );
  await page.goto('/painel/conta');
  await page.getByRole('button', { name: 'Enviar link' }).click();
  await expect(page.getByText('Link enviado!')).toBeVisible();
});

test('esqueci minha senha não diz se a conta existe', async ({ page }) => {
  await page.route(`${SAMPLE_API_URL}/api/auth/forgot-password`, (route) =>
    route.fulfill({ status: 204 }),
  );
  await page.goto('/entrar');
  await page.getByRole('link', { name: 'Esqueci minha senha' }).click();
  await page.getByLabel('E-mail da conta').fill('ana@exemplo.com');
  const forgot = page.waitForRequest(`${SAMPLE_API_URL}/api/auth/forgot-password`);
  await page.getByRole('button', { name: 'Enviar link' }).click();
  expect((await forgot).postDataJSON()).toEqual({ email: 'ana@exemplo.com' });
  await expect(page.getByText('Se houver uma conta com ana@exemplo.com')).toBeVisible();
});

test('o link do e-mail cria uma senha nova e leva para o login', async ({ page }) => {
  await page.route(`${SAMPLE_API_URL}/api/auth/reset-password`, (route) =>
    route.fulfill({ status: 204 }),
  );
  await page.goto('/nova-senha#codigo-do-link');
  await page.getByLabel('Nova senha', { exact: true }).fill('senha-nova-de-teste');
  await page.getByLabel('Confirmar nova senha').fill('outra');
  await page.getByRole('button', { name: 'Salvar nova senha' }).click();
  await expect(page.getByText('As senhas não conferem.')).toBeVisible();

  await page.getByLabel('Confirmar nova senha').fill('senha-nova-de-teste');
  const reset = page.waitForRequest(`${SAMPLE_API_URL}/api/auth/reset-password`);
  await page.getByRole('button', { name: 'Salvar nova senha' }).click();
  expect((await reset).postDataJSON()).toEqual({
    code: 'codigo-do-link',
    newPassword: 'senha-nova-de-teste',
  });
  await expect(page).toHaveURL(/\/entrar$/);
});

test('um link vencido explica o que fazer', async ({ page }) => {
  await page.route(`${SAMPLE_API_URL}/api/auth/confirm-email`, (route) =>
    route.fulfill({ status: 400, json: { title: 'Este link não vale mais. Peça um novo.' } }),
  );
  await page.goto('/confirmar-email#vencido');
  await page.getByRole('button', { name: 'Confirmar' }).click();
  await expect(page.getByText('Este link não vale mais.')).toBeVisible();

  await page.goto('/nova-senha');
  await expect(page.getByRole('heading', { name: 'Link incompleto' })).toBeVisible();
});

for (const emailChanged of [false, true]) {
  test(`confirmar o e-mail ${emailChanged ? 'trocado pede para entrar de novo' : 'mantém a sessão'}`, async ({
    page,
  }) => {
    await openAs(page, 'member');
    await page.route(`${SAMPLE_API_URL}/api/auth/confirm-email`, (route) =>
      route.fulfill({ json: { emailChanged } }),
    );
    await page.goto('/confirmar-email#codigo');
    const confirm = page.waitForRequest(`${SAMPLE_API_URL}/api/auth/confirm-email`);
    await page.getByRole('button', { name: 'Confirmar' }).click();
    expect((await confirm).postDataJSON()).toEqual({ code: 'codigo' });
    await expect(page.getByRole('heading', { name: 'E-mail confirmado' })).toBeVisible();

    await page.goto('/painel/conta');
    await expect(page).toHaveURL(emailChanged ? /\/entrar/ : /\/painel\/conta$/);
  });
}

test('a página Sobre nós mostra só os autores com perfil preenchido', async ({ page }) => {
  await page.goto('/sobre');
  await expect(page.getByRole('heading', { name: 'Ana', exact: true })).toBeVisible();
  await expect(page.getByText('Culinária favorita: Mineira')).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Beto' })).toHaveCount(0);
});

for (const colorScheme of ['light', 'dark'] as const) {
  for (const path of ['/painel/permissoes', '/painel/conta']) {
    test(`${path} segue as regras de acessibilidade (${colorScheme})`, async ({ page }) => {
      await openAs(page, 'superAdmin');
      await page.emulateMedia({ colorScheme });
      await page.goto(path);
      await expect(
        page.getByText(path.endsWith('conta') ? 'Meu perfil' : 'Caio').first(),
      ).toBeVisible();

      const { violations } = await new AxeBuilder({ page })
        .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
        .analyze();
      expect(violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target).join(' | ')}`)).toEqual(
        [],
      );
    });
  }
}
