import { defineConfig, devices } from '@playwright/test';

const baseURL = 'http://localhost:4300';

/**
 * Testes no navegador, sobre o site gerado por `npm run build` (dados de exemplo).
 * A API fica desligada: o que não vem pronto na página é simulado em cada teste.
 */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: !!process.env['CI'],
  reporter: [['list'], ['html', { open: 'never' }]],
  use: { baseURL, trace: 'on-first-retry' },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'] } },
    { name: 'celular', use: { ...devices['Pixel 7'] } },
  ],
  webServer: { command: 'node scripts/serve-site.mjs', url: baseURL },
});
