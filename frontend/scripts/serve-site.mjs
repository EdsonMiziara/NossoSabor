// Serve dist/ como a Vercel: arquivos prontos primeiro, depois a regra do vercel.json. Só para testes.
import { existsSync, readFileSync, statSync } from 'node:fs';
import { createServer } from 'node:http';
import { extname } from 'node:path';

const PORT = 4300;
const root = new URL('../', import.meta.url);
const browserDir = new URL('dist/frontend/browser/', root);
const { headers, rewrites } = JSON.parse(readFileSync(new URL('vercel.json', root), 'utf8'));
const fallback = rewrites[0].destination;

const CONTENT_TYPES = {
  '.css': 'text/css',
  '.html': 'text/html; charset=utf-8',
  '.jpg': 'image/jpeg',
  '.js': 'text/javascript',
  '.json': 'application/json',
  '.mjs': 'text/javascript',
  '.png': 'image/png',
  '.txt': 'text/plain',
  '.webp': 'image/webp',
  '.woff2': 'font/woff2',
  '.xml': 'application/xml',
};

/** URL já resolve os "..", então o caminho nunca sai de dist/. */
function findFile(pathname) {
  const file = new URL(`.${pathname}`, browserDir);
  if (existsSync(file) && statSync(file).isFile()) return file;

  const page = new URL(`.${pathname.replace(/\/?$/, '/index.html')}`, browserDir);
  return existsSync(page) ? page : new URL(`.${fallback}`, browserDir);
}

if (!existsSync(browserDir)) {
  console.error('✖ Rode npm run build antes.');
  process.exit(1);
}

createServer((request, response) => {
  const { pathname } = new URL(request.url, `http://localhost:${PORT}`);
  const file = findFile(pathname);

  for (const rule of headers) {
    if (!new RegExp(`^${rule.source}$`).test(pathname)) continue;
    for (const { key, value } of rule.headers) response.setHeader(key, value);
  }
  response.setHeader('Content-Type', CONTENT_TYPES[extname(file.pathname)] ?? 'text/plain');
  response.end(readFileSync(file));
}).listen(PORT, () => console.log(`Site em http://localhost:${PORT}`));
