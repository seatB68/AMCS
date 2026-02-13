import { defineConfig, devices } from '@playwright/test'

export default defineConfig({
  forbidOnly: Boolean(process.env.CI),
  fullyParallel: false,
  outputDir: 'playwright/results/',
  reporter: [
    ['list'],
    [
      'monocart-reporter',
      {
        name: 'AMCS Coverage Report',
        outputFile: './playwright/results/coverage-report.html',
        coverage: {
          lcov: true,
          reports: ['html', 'lcov', 'text-summary'],
          entryFilter: (entry: { url: string }) =>
            (entry.url.includes('next/static/chunks') ||
              entry.url.includes('next/server/app') ||
              entry.url.includes('localhost')) &&
            !entry.url.includes('node_modules'),
          sourceFilter: (sourcePath: string) =>
            sourcePath.includes('src/') && !sourcePath.includes('node_modules'),
          sourcePath: (fileSource: string) => {
            const prefixes = ['_N_E/', 'amcs-ui/', 'webpack://_N_E/']
            for (const pre of prefixes) {
              if (fileSource.includes(pre)) {
                return fileSource.split(pre).pop() ?? fileSource
              }
            }
            return fileSource
          },
        },
      },
    ],
  ],
  retries: process.env.CI ? 2 : 0,
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  testDir: './tests',
  use: {
    baseURL: 'http://127.0.0.1:3000',
    trace: 'on-first-retry',
    ignoreHTTPSErrors: true,
  },
  webServer: {
    command: 'npx next dev --webpack',
    url: 'http://127.0.0.1:3000',
    reuseExistingServer: !process.env.CI,
    timeout: 120000,
  },
  workers: process.env.CI ? 1 : undefined,
})
