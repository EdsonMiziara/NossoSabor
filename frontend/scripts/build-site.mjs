// Gera o site com as páginas públicas já prontas em HTML.
//   npm run build          usa dados de exemplo; é o build dos testes, não o publica
//   npm run build:vercel   usa a API da variável API_URL
import { spawn } from 'node:child_process';
import { createHash } from 'node:crypto';
import { readFileSync, writeFileSync } from 'node:fs';
import { setTimeout as wait } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';
import { SAMPLE_API_URL, startSampleApi } from './sample-api.mjs';

const root = new URL('../', import.meta.url);
const outputDir = new URL('dist/frontend/', root);
const browserDir = new URL('browser/', outputDir);

/** A API gratuita dorme sem uso e leva até um minuto para acordar, junto com o banco. */
const API_WAIT_MS = 5 * 60_000;
const API_RETRY_MS = 10_000;

await (process.argv.includes('--sample') ? buildWithSampleData() : buildWithRealApi()).catch(
  (error) => {
    console.error(`✖ ${error.message}`);
    process.exit(1);
  },
);

async function buildWithSampleData() {
  const stopApi = await startSampleApi();
  try {
    await buildAngular('production,sample');
    finishPages(SAMPLE_API_URL);
  } finally {
    stopApi();
  }
  console.log('✔ Build com dados de exemplo, só para testes. Para publicar: npm run build:vercel');
}

async function buildWithRealApi() {
  const apiUrl = readApiUrl();
  writeFileSync(
    new URL('src/environments/environment.ts', root),
    `export const environment = {\n  apiUrl: '${apiUrl}',\n};\n`,
  );
  await waitForApi(apiUrl);
  await buildAngular('production');
  finishPages(apiUrl);
  console.log(`✔ Site pronto, com os dados de ${apiUrl}`);
}

function readApiUrl() {
  const raw = process.env.API_URL;
  if (!raw) {
    throw new Error(
      'Defina a variável de ambiente API_URL (ex.: https://app-nossosabor-api-xxxx.azurewebsites.net).',
    );
  }
  if (!URL.canParse(raw)) throw new Error(`API_URL inválida: ${raw}`);

  const url = new URL(raw);
  if (url.protocol !== 'https:') throw new Error('API_URL precisa usar https.');
  return url.origin + url.pathname.replace(/\/+$/, '');
}

/** Sem a API não há o que publicar: o build falha e a versão anterior continua no ar. */
async function waitForApi(apiUrl) {
  const deadline = Date.now() + API_WAIT_MS;
  while (Date.now() < deadline) {
    const response = await fetch(`${apiUrl}/api/stats`, {
      signal: AbortSignal.timeout(60_000),
    }).catch(() => null);
    if (response?.ok) return;

    console.log(
      `… A API ainda não respondeu (${response?.status ?? 'sem conexão'}). Tentando de novo.`,
    );
    await wait(API_RETRY_MS);
  }
  throw new Error(`A API não respondeu em ${API_WAIT_MS / 60_000} minutos: ${apiUrl}`);
}

/** Assíncrono de propósito: a API de exemplo roda neste mesmo processo. */
async function buildAngular(configuration) {
  const cli = new URL('node_modules/@angular/cli/bin/ng.js', root);
  const child = spawn(process.execPath, [fileURLToPath(cli), 'build', '-c', configuration], {
    cwd: root,
    stdio: 'inherit',
  });
  const exitCode = await new Promise((resolve) => child.once('close', resolve));
  if (exitCode !== 0) throw new Error('O build do Angular falhou.');
}

function finishPages(apiUrl) {
  const { routes } = JSON.parse(
    readFileSync(new URL('prerendered-routes.json', outputDir), 'utf8'),
  );
  const pages = Object.keys(routes).map((route) => `${route.replace(/^\/|\/$/g, '')}/index.html`);
  const apiOrigin = new URL(apiUrl).origin;

  const publicUrls = pages.map((page) => {
    const html = secure(page.replace(/^\//, ''), apiOrigin);
    const failedRequest = html.match(/"failed-request":("[^"]+")/)?.[1];
    if (failedRequest)
      throw new Error(`A página ${page} ficou sem dados: ${JSON.parse(failedRequest)} falhou.`);

    const publicUrl = html.match(/<link rel="canonical" href="([^"]+)"/)?.[1];
    if (!publicUrl) throw new Error(`A página ${page} não foi gerada por inteiro.`);
    return publicUrl;
  });
  // A página vazia que o navegador completa sozinho (login, painel e restaurantes novos).
  secure('index.csr.html', apiOrigin);

  writeSitemap(publicUrls);
}

function secure(page, apiOrigin) {
  const file = new URL(page, browserDir);
  const html = readFileSync(file, 'utf8');
  const policy = contentSecurityPolicy(apiOrigin, inlineScriptHashes(html));
  const secured = html.replace(
    /<meta charset="utf-8" ?\/?>/,
    `$&<meta http-equiv="Content-Security-Policy" content="${policy}">`,
  );
  if (secured === html) throw new Error(`Não foi possível incluir a CSP em ${page}.`);

  writeFileSync(file, secured);
  return secured;
}

/** O Angular escreve na página scripts que guardam os cliques dados antes de o site carregar. */
function inlineScriptHashes(html) {
  return [...html.matchAll(/<script([^>]*)>([^]*?)<\/script>/g)]
    .filter(([, attributes]) => !/\bsrc=|application\/json/.test(attributes))
    .map(([, , code]) => `'sha256-${createHash('sha256').update(code).digest('base64')}'`);
}

/**
 * O que o navegador pode carregar. Vai no HTML, e não no vercel.json, porque depende do endereço da API.
 * 'unsafe-inline' vale só para estilos: o Angular escreve os dos componentes na página.
 */
function contentSecurityPolicy(apiOrigin, scriptHashes) {
  return Object.entries({
    'default-src': "'self'",
    'script-src': ["'self'", ...scriptHashes].join(' '),
    'style-src': "'self' 'unsafe-inline'",
    'img-src': `'self' data: blob: https://res.cloudinary.com ${apiOrigin}`,
    'connect-src': `'self' ${apiOrigin} https://formspree.io https://tiles.openfreemap.org`,
    'worker-src': "'self'",
    'object-src': "'none'",
    'base-uri': "'self'",
    'form-action': "'self'",
  })
    .map(([directive, sources]) => `${directive} ${sources}`)
    .join('; ');
}

function writeSitemap(urls) {
  const entries = urls.map((url) => `  <url><loc>${url}</loc></url>`).join('\n');
  writeFileSync(
    new URL('sitemap.xml', browserDir),
    `<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n${entries}\n</urlset>\n`,
  );
}
