// Gera src/environments/environment.ts a partir da variável API_URL.
// Usado no build da Vercel: configure API_URL em Project Settings > Environment Variables.
import { writeFileSync } from 'node:fs';

const raw = process.env.API_URL;
if (!raw) {
  console.error('✖ Defina a variável de ambiente API_URL (ex.: https://app-nossosabor-api-xxxx.azurewebsites.net).');
  process.exit(1);
}

let url;
try {
  url = new URL(raw);
} catch {
  console.error(`✖ API_URL inválida: ${raw}`);
  process.exit(1);
}

if (url.protocol !== 'https:') {
  console.error('✖ API_URL precisa usar https.');
  process.exit(1);
}

const apiUrl = url.origin + url.pathname.replace(/\/+$/, '');
writeFileSync(
  new URL('../src/environments/environment.ts', import.meta.url),
  `export const environment = {\n  apiUrl: '${apiUrl}',\n};\n`,
);
console.log(`✔ API_URL configurada: ${apiUrl}`);
