import type { Page } from '@playwright/test'

const mockCustomers = [
  { id: 'c1111111-1111-1111-1111-111111111111', firstName: 'John', lastName: 'Smith' },
  { id: 'c2222222-2222-2222-2222-222222222222', firstName: 'Jane', lastName: 'Doe' },
]

const mockContractors = [
  { id: 'ct111111-1111-1111-1111-111111111111', name: 'Bob Builder', rating: 4.5 },
  { id: 'ct222222-2222-2222-2222-222222222222', name: 'Alice Constructor', rating: 4.8 },
]

const mockJobs = [
  {
    id: 'j1111111-1111-1111-1111-111111111111',
    startDate: '2025-02-01',
    dueDate: '2025-02-15',
    budget: 5000,
    description: 'Kitchen renovation',
    customerId: 'c1111111-1111-1111-1111-111111111111',
    acceptedOfferId: null,
  },
  {
    id: 'j2222222-2222-2222-2222-222222222222',
    startDate: '2025-02-10',
    dueDate: '2025-02-20',
    budget: 3000,
    description: 'Bathroom remodel',
    customerId: 'c1111111-1111-1111-1111-111111111111',
    acceptedOfferId: null,
  },
]

const mockOffers = [
  {
    id: 'o1111111-1111-1111-1111-111111111111',
    price: 4500,
    jobId: 'j1111111-1111-1111-1111-111111111111',
    contractorId: 'ct111111-1111-1111-1111-111111111111',
    createdAt: '2025-02-02T10:00:00Z',
  },
]

export async function setupApiMocks(page: Page) {
  await page.route('**/customers**', async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(mockCustomers) })
    } else if (route.request().method() === 'POST') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ id: 'new-customer-id' }) })
    } else {
      await route.fulfill({ status: 404 })
    }
  })

  await page.route('**/contractors**', async (route) => {
    if (route.request().method() === 'GET') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(mockContractors) })
    } else if (route.request().method() === 'POST') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ id: 'new-contractor-id' }) })
    } else {
      await route.fulfill({ status: 404 })
    }
  })

  await page.route('**/jobs**', async (route) => {
    const url = route.request().url()
    if (route.request().method() === 'GET') {
      if (url.match(/\/jobs\/[^/?]+$/)) {
        await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(mockJobs[0]) })
      } else {
        await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(mockJobs) })
      }
    } else if (route.request().method() === 'POST') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ ...mockJobs[0], id: 'new-job-id' }) })
    } else {
      await route.fulfill({ status: 404 })
    }
  })

  await page.route('**/joboffers/job/**', async (route) => {
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(mockOffers) })
  })
  await page.route('**/joboffers/accept', async (route) => {
    if (route.request().method() === 'POST') {
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({}) })
    } else {
      await route.fulfill({ status: 404 })
    }
  })
  await page.route('**/joboffers', async (route) => {
    if (route.request().method() === 'POST') {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ id: 'new-offer-id', ...mockOffers[0] }),
      })
    } else {
      await route.fulfill({ status: 404 })
    }
  })
}
