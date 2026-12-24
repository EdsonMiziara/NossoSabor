import { defineConfig, devices } from '@playwright/test';

const baseURL = 'http://localhost:4300';

/** Testes no navegador. A API é simulada em cada teste, então só o site precisa rodar. */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: { baseURL, trace: 'on-first-retry' },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'] } },
    { name: 'celular', use: { ...devices['Pixel 7'] } },
  ],
  webServer: {
    command: 'npx ng serve --port 4300',
    url: baseURL,
    timeout: 120_000,
  },
});
