// Mantém src/fonts/material-symbols.woff2 só com os ícones usados no site.
//   npm run icons            baixa a fonte de novo com os ícones usados hoje
//   node scripts/icons.mjs --check   falha se faltar algum (ele apareceria na tela como palavra)
import { globSync, readFileSync, writeFileSync } from 'node:fs';

const root = new URL('../', import.meta.url);
const listFile = new URL('src/fonts/material-symbols.json', root);
const fontFile = new URL('src/fonts/material-symbols.woff2', root);

// O Google só devolve woff2 para navegadores que ele conhece.
const BROWSER =
  'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36';

function findUsedIcons() {
  const used = new Set();
  const addAll = (text, pattern) => {
    for (const [, name] of text.matchAll(pattern)) used.add(name);
  };

  for (const file of globSync('src/app/**/*.{ts,html}', { cwd: root })) {
    if (file.endsWith('.spec.ts')) continue;
    const source = readFileSync(new URL(file.replaceAll('\\', '/'), root), 'utf8');

    // <span class="icon">nome</span> e <span class="icon">{{ condicao ? 'nome' : 'outro' }}</span>
    for (const [, content] of source.matchAll(
      /class="(?:[^"]* )?icon(?: [^"]*)?"[^>]*>([^<]*)</g,
    )) {
      addAll(content, /^\s*([a-z_\d]+)\s*$/g);
      addAll(content, /[?:]\s*'([a-z_\d]+)'/g);
    }
    // icon="nome", icon: 'nome', icon = input('nome') e as constantes ICONS
    addAll(source, /\bicon="([a-z_\d]+)"/g);
    addAll(source, /\bicon(?:: | = input\()'([a-z_\d]+)'/g);
    for (const [, body] of source.matchAll(/\bICONS = \{([^}]*)\}/g)) {
      addAll(body, /'([a-z_\d]+)'/g);
    }
  }
  return [...used].sort();
}

async function download(icons) {
  const css = await fetch(
    `https://fonts.googleapis.com/css2?family=Material+Symbols+Rounded:FILL@0..1&icon_names=${icons}`,
    { headers: { 'User-Agent': BROWSER } },
  );
  if (!css.ok) throw new Error(`O Google recusou a lista de ícones (${css.status}): ${icons}`);

  const url = (await css.text()).match(/url\((\S+?)\) format\('woff2'\)/)?.[1];
  if (!url) throw new Error('A resposta do Google não trouxe uma fonte woff2.');

  const font = await fetch(url);
  if (!font.ok) throw new Error(`Não foi possível baixar a fonte (${font.status}).`);
  return Buffer.from(await font.arrayBuffer());
}

const used = findUsedIcons();

if (process.argv.includes('--check')) {
  const available = new Set(JSON.parse(readFileSync(listFile, 'utf8')));
  const missing = used.filter((icon) => !available.has(icon));
  if (missing.length) {
    console.error(`✖ Ícones fora da fonte: ${missing.join(', ')}. Rode: npm run icons`);
    process.exit(1);
  }
  console.log(`✔ Os ${used.length} ícones usados estão na fonte.`);
} else {
  const font = await download(used);
  writeFileSync(fontFile, font);
  writeFileSync(listFile, `${JSON.stringify(used, null, 2)}\n`);
  console.log(`✔ Fonte com ${used.length} ícones (${Math.round(font.length / 1024)} KB).`);
}
