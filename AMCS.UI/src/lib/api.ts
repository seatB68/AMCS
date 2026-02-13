// Client fetches AMCS API directly (CORS enabled). No proxy.
const API_BASE = process.env.NEXT_PUBLIC_API_URL ?? 'http://localhost:5202';

// Matches AMCS API DTOs (camelCase JSON from ASP.NET Core)
export type CustomerSearchResult = { firstName: string; lastName: string; id: string };
export type ContractorDto = { id: string; name: string; rating: number };
export type JobDto = {
  id: string;
  startDate: string;
  dueDate: string;
  budget: number;
  description: string;
  customerId: string;
  customerName?: string;
  acceptedOfferId: string | null;
};
export type JobOfferDto = {
  id: string;
  price: number;
  jobId: string;
  contractorId: string;
  createdAt: string;
};

export const api = {
  /** Search customers by query params: id (GUID) and/or lastName. At least one required. */
  async searchCustomers(id?: string, lastName?: string) {
    const params = new URLSearchParams();
    if (id) params.set('id', id);
    if (lastName) params.set('lastName', lastName);
    const q = params.toString();
    if (!q) throw new Error('Provide at least one of: id, lastName');
    const res = await fetch(`${API_BASE}/customers?${q}`);
    if (!res.ok) throw new Error(await res.text());
    return res.json() as Promise<CustomerSearchResult[]>;
  },

  /** Path-based search: GET /customers/{search} - search is GUID or last name fragment (e.g. "smi"). */
  async searchCustomersByPath(search: string) {
    if (!search?.trim()) throw new Error('Search term required');
    const res = await fetch(`${API_BASE}/customers/${encodeURIComponent(search.trim())}`);
    if (!res.ok) throw new Error(await res.text());
    return res.json() as Promise<CustomerSearchResult[]>;
  },

  async searchContractors(id?: string, name?: string) {
    const params = new URLSearchParams();
    if (id) params.set('id', id);
    if (name) params.set('name', name);
    const q = params.toString();
    const res = await fetch(`${API_BASE}/contractors${q ? `?${q}` : ''}`);
    if (!res.ok) throw new Error(await res.text());
    return res.json() as Promise<ContractorDto[]>;
  },

  async getJobs(skip = 0, take = 50) {
    const res = await fetch(`${API_BASE}/jobs?skip=${skip}&take=${take}`);
    if (!res.ok) {
      const body = await res.text();
      let msg = body;
      try {
        const j = JSON.parse(body);
        if (j?.error) msg = j.error;
      } catch { /* ignore */ }
      throw new Error(msg || `Jobs API failed (${res.status})`);
    }
    return res.json() as Promise<JobDto[]>;
  },

  async getJob(id: string) {
    const res = await fetch(`${API_BASE}/jobs/${id}`);
    if (!res.ok) throw new Error(await res.text());
    return res.json() as Promise<JobDto>;
  },

  async createJob(data: {
    startDate: string;
    dueDate: string;
    budget: number;
    description: string;
    customerId: string;
  }) {
    const res = await fetch(`${API_BASE}/jobs`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text());
    // 201 = created, 202 = queued (consumer will persist)
    return res.json() as Promise<JobDto | { jobId: string; message: string }>;
  },

  async getJobOffers(jobId: string) {
    const res = await fetch(`${API_BASE}/joboffers/job/${jobId}`);
    if (!res.ok) throw new Error(await res.text());
    return res.json() as Promise<JobOfferDto[]>;
  },

  async createJobOffer(data: { price: number; jobId: string; contractorId: string }) {
    const res = await fetch(`${API_BASE}/joboffers`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text());
    return res.json() as Promise<JobOfferDto | { offerId: string; message: string }>;
  },

  async acceptOffer(offerId: string, customerId: string) {
    const res = await fetch(`${API_BASE}/joboffers/accept`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ offerId, customerId }),
    });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
  },

  async createCustomer(data: { id: string; firstName: string; lastName: string }) {
    const res = await fetch(`${API_BASE}/customers`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
  },

  async createContractor(data: { id: string; name: string; rating: number }) {
    const res = await fetch(`${API_BASE}/contractors`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(data),
    });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
  },
};
