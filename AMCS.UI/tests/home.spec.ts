import { addCoverageReport } from 'monocart-reporter'
import { expect, test } from '@playwright/test'
import { setupApiMocks } from './api-mocks'

test.beforeEach(async ({ page }) => {
  await setupApiMocks(page)
  await page.coverage.startJSCoverage({ resetOnNavigation: false })
})

test.afterEach(async ({ page }) => {
  const coverage = await page.coverage.stopJSCoverage()
  await addCoverageReport(coverage, test.info())
})

test('displays Job Marketplace heading', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: /Job Marketplace/i })).toBeVisible()
})

test('displays navigation and tabs', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('link', { name: /AMCS Marketplace/i })).toBeVisible()
  const mainTabs = page.locator('.tabs').first()
  await expect(mainTabs.getByRole('button', { name: 'Search' })).toBeVisible()
  await expect(mainTabs.getByRole('button', { name: 'Post Job' })).toBeVisible()
  await expect(mainTabs.getByRole('button', { name: 'Create Offer' })).toBeVisible()
  await expect(mainTabs.getByRole('button', { name: 'Accept Offer' })).toBeVisible()
})

test('Search tab: switch to customers search and search', async ({ page }) => {
  await page.goto('/')
  await page.locator('.tabs').first().getByRole('button', { name: 'Search' }).click()
  await page.getByRole('button', { name: 'Customers' }).click()
  await page.getByPlaceholder(/GUID or last name/i).fill('smi')
  await page.getByRole('button', { name: 'Search' }).last().click()
  await expect(page.getByText('John Smith')).toBeVisible()
})

test('Search tab: switch to contractors search and search', async ({ page }) => {
  await page.goto('/')
  await page.locator('.tabs').first().getByRole('button', { name: 'Search' }).click()
  await page.getByRole('button', { name: 'Contractors' }).click()
  await page.getByPlaceholder('ID (optional)').fill('ct1')
  await page.getByRole('button', { name: 'Search' }).last().click()
  await expect(page.getByText('Bob Builder')).toBeVisible()
})

test('Search tab: load jobs', async ({ page }) => {
  await page.goto('/')
  await page.locator('.tabs').first().getByRole('button', { name: 'Search' }).click()
  await page.locator('.tabs').nth(1).getByRole('button', { name: 'Jobs' }).click()
  await page.getByRole('button', { name: 'Load Jobs' }).click()
  await expect(page.getByText('Kitchen renovation')).toBeVisible()
})

test('Post Job tab: displays form', async ({ page }) => {
  await page.goto('/')
  await page.locator('.tabs').first().getByRole('button', { name: 'Post Job' }).click()
  await expect(page.getByRole('heading', { name: /Post a Job/i })).toBeVisible()
  await expect(page.locator('textarea').first()).toBeVisible()
  await expect(page.locator('input[type="number"]').first()).toBeVisible()
})

test('Post Job tab: search customer and select', async ({ page }) => {
  await page.goto('/')
  await page.locator('.tabs').first().getByRole('button', { name: 'Post Job' }).click()
  await page.getByPlaceholder(/Search by last name or GUID/i).fill('smith')
  await page.getByRole('button', { name: 'Search' }).last().click()
  await page.getByRole('button', { name: 'John Smith' }).click()
  await expect(page.getByText(/Selected:.*John Smith/i)).toBeVisible()
})

test('Create Offer tab: displays form and job dropdown', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.locator('.tabs').first().getByRole('button', { name: 'Create Offer' }).click()
  await expect(page.getByRole('heading', { name: /Create Job Offer/i })).toBeVisible()
  await expect(page.locator('select')).toBeVisible()
})

test('Create Offer tab: search contractor and select', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.locator('.tabs').first().getByRole('button', { name: 'Create Offer' }).click()
  await page.getByPlaceholder('ID (GUID)').fill('ct1')
  await page.getByRole('button', { name: 'Search' }).last().click()
  await expect(page.getByText('Bob Builder').first()).toBeVisible()
  await page.getByRole('button', { name: /Bob Builder/ }).filter({ hasText: /Rating/ }).click()
  await expect(page.getByText(/Selected:.*Bob Builder/i)).toBeVisible()
})

test('Create Offer tab: submit offer with contractor and job', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.locator('.tabs').first().getByRole('button', { name: 'Create Offer' }).click()
  await page.getByPlaceholder('ID (GUID)').fill('ct1')
  await page.getByRole('button', { name: 'Search' }).last().click()
  await page.getByRole('button', { name: /Bob Builder/ }).filter({ hasText: /Rating/ }).click()
  await page.locator('select').selectOption({ index: 1 })
  await page.locator('input[type="number"]').last().fill('4000')
  await page.getByRole('button', { name: 'Create Offer' }).last().click()
  await expect(page.getByText('Offer created.')).toBeVisible()
})

test('Accept Offer tab: select job and view offers', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.locator('.tabs').first().getByRole('button', { name: 'Accept Offer' }).click()
  await page.getByRole('button', { name: /Kitchen renovation/ }).click()
  await expect(page.getByText(/Offers for:.*Kitchen renovation/i)).toBeVisible()
  await expect(page.getByText('Contractor').first()).toBeVisible()
})

test('Accept Offer tab: accept an offer', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.locator('.tabs').first().getByRole('button', { name: 'Accept Offer' }).click()
  await page.getByRole('button', { name: /Kitchen renovation/ }).click()
  await page.getByRole('button', { name: 'Accept', exact: true }).click()
  await expect(page.getByText('Offer accepted.')).toBeVisible()
})

test('Impersonation bar: switch to customer mode and search', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Customer' }).first().click()
  await page.getByPlaceholder(/Search customer/i).fill('smith')
  await page.getByRole('button', { name: 'Search' }).first().click()
  await page.getByRole('button', { name: 'John Smith' }).first().click()
  await expect(page.getByText(/Customer:.*John Smith/i)).toBeVisible()
})

test('Impersonation bar: switch to contractor mode and search', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Contractor' }).first().click()
  await page.getByPlaceholder('Contractor ID').fill('ct1')
  await page.getByRole('button', { name: 'Search' }).first().click()
  await page.getByRole('button', { name: /Bob Builder.*4\.5/ }).click()
  await expect(page.getByText(/Contractor:.*Bob Builder/i)).toBeVisible()
})

test('Impersonation bar: clear actor', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Customer' }).first().click()
  await page.getByPlaceholder(/Search customer/i).fill('smith')
  await page.getByRole('button', { name: 'Search' }).first().click()
  await page.getByRole('button', { name: 'John Smith' }).first().click()
  await expect(page.getByText(/Customer:.*John Smith/i)).toBeVisible()
  await page.getByRole('button', { name: 'Clear' }).click()
  await expect(page.getByText(/Customer:.*John Smith/i)).not.toBeVisible()
})

test('Post Job with impersonated customer', async ({ page }) => {
  await page.goto('/')
  await page.getByRole('button', { name: 'Customer' }).first().click()
  await page.getByPlaceholder(/Search customer/i).fill('smith')
  await page.getByRole('button', { name: 'Search' }).first().click()
  await page.getByRole('button', { name: 'John Smith' }).first().click()
  await page.locator('.tabs').first().getByRole('button', { name: 'Post Job' }).click()
  await expect(page.getByText(/Posting as:.*John Smith/i)).toBeVisible()
  await page.locator('textarea').first().fill('Test job')
  await page.locator('input[type="number"]').first().fill('2000')
  await page.getByRole('button', { name: 'Post Job' }).last().click()
  await expect(page.getByText('Job posted successfully.')).toBeVisible()
})

test('Create Offer with impersonated contractor', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.getByRole('button', { name: 'Contractor' }).first().click()
  await page.getByPlaceholder('Contractor ID').fill('ct1')
  await page.getByRole('button', { name: 'Search' }).first().click()
  await page.getByRole('button', { name: /Bob Builder/ }).filter({ hasText: /4\.5/ }).click()
  await page.locator('.tabs').first().getByRole('button', { name: 'Create Offer' }).click()
  await expect(page.getByText(/Submitting as:.*Bob Builder/i)).toBeVisible()
  await page.locator('select').selectOption({ index: 1 })
  await page.locator('input[type="number"]').last().fill('3500')
  await page.getByRole('button', { name: 'Create Offer' }).last().click()
  await expect(page.getByText('Offer created.')).toBeVisible()
})

test('Accept Offer with impersonated customer', async ({ page }) => {
  await page.goto('/')
  await page.waitForLoadState('networkidle')
  await page.getByRole('button', { name: 'Customer' }).first().click()
  await page.getByPlaceholder(/Search customer/i).fill('smith')
  await page.getByRole('button', { name: 'Search' }).first().click()
  await page.getByRole('button', { name: 'John Smith' }).first().click()
  await page.locator('.tabs').first().getByRole('button', { name: 'Accept Offer' }).click()
  await page.getByRole('button', { name: /Kitchen renovation/ }).click()
  await page.getByRole('button', { name: 'Accept', exact: true }).click()
  await expect(page.getByText('Offer accepted.')).toBeVisible()
})

test('Search customers with Enter key', async ({ page }) => {
  await page.goto('/')
  await page.locator('.tabs').first().getByRole('button', { name: 'Search' }).click()
  await page.getByRole('button', { name: 'Customers' }).click()
  await page.getByPlaceholder(/GUID or last name/i).fill('smi')
  await page.getByPlaceholder(/GUID or last name/i).press('Enter')
  await expect(page.getByText('John Smith')).toBeVisible()
})

test('API error banner and retry', async ({ page }) => {
  await page.route('**/jobs**', (route) => route.fulfill({ status: 500, body: 'Server error' }))
  await page.goto('/')
  await expect(page.getByText(/Cannot reach AMCS API/i)).toBeVisible()
  await page.route('**/jobs**', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'application/json',
      body: JSON.stringify([{
        id: 'j1',
        startDate: '2025-02-01',
        dueDate: '2025-02-15',
        budget: 5000,
        description: 'Fixed',
        customerId: 'c1',
        acceptedOfferId: null,
      }]),
    })
  })
  await page.getByRole('button', { name: 'Retry' }).click()
  await expect(page.getByText(/Cannot reach AMCS API/i)).not.toBeVisible()
})
