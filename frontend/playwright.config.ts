import { defineConfig, devices } from '@playwright/test'

// Las pruebas e2e corren contra la app completa (API + frontend + PostgreSQL):
//   docker compose --profile full up -d --build   # desde la raíz del repo
//   npm run e2e
export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [['github'], ['html', { open: 'never' }]] : 'list',
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:8080',
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
})
