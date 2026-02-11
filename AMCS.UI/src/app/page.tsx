'use client'

import { useState, useEffect } from 'react'
import { api, type CustomerSearchResult, type ContractorDto, type JobDto, type JobOfferDto } from '@/lib/api'

type Tab = 'search' | 'post' | 'create-offer' | 'accept'

type Actor = { type: 'customer'; customer: CustomerSearchResult } | { type: 'contractor'; contractor: ContractorDto } | null

export default function Home() {
  const [tab, setTab] = useState<Tab>('search')
  const [jobs, setJobs] = useState<JobDto[]>([])
  const [selectedJob, setSelectedJob] = useState<JobDto | null>(null)
  const [offers, setOffers] = useState<JobOfferDto[]>([])
  const [apiError, setApiError] = useState<string | null>(null)
  const [actor, setActor] = useState<Actor>(null)

  const loadJobs = () => {
    setApiError(null)
    api.getJobs().then(setJobs).catch((e) => setApiError(e instanceof Error ? e.message : 'API failed'))
  }

  useEffect(() => {
    loadJobs()
  }, [])

  const loadOffers = (jobId: string) => {
    setSelectedJob(jobs.find((j) => j.id === jobId) ?? null)
    api.getJobOffers(jobId).then(setOffers).catch(console.error)
  }

  return (
    <>
      <nav>
        <ul>
          <li><a href="/">AMCS Marketplace</a></li>
          <li><a href="/">Home</a></li>
        </ul>
      </nav>

      <div className="container">
        <h1>Job Marketplace</h1>

        {apiError && (
          <div className="api-error-banner">
            <strong>Cannot reach AMCS API.</strong> Start it in another terminal: <code>cd AMCS && dotnet run</code>
            <button type="button" onClick={loadJobs} className="retry-btn">Retry</button>
          </div>
        )}

        <ImpersonationBar actor={actor} onActorChange={setActor} />

        <div className="tabs">
          <button className={tab === 'search' ? 'active' : ''} onClick={() => setTab('search')}>
            Search
          </button>
          <button className={tab === 'post' ? 'active' : ''} onClick={() => setTab('post')}>
            Post Job
          </button>
          <button className={tab === 'create-offer' ? 'active' : ''} onClick={() => setTab('create-offer')}>
            Create Offer
          </button>
          <button className={tab === 'accept' ? 'active' : ''} onClick={() => setTab('accept')}>
            Accept Offer
          </button>
        </div>

        {tab === 'search' && <SearchTab />}
        {tab === 'post' && <PostJobTab impersonatedCustomer={actor?.type === 'customer' ? actor.customer : null} onPosted={loadJobs} />}
        {tab === 'create-offer' && (
          <CreateOfferTab
            jobs={jobs}
            impersonatedContractor={actor?.type === 'contractor' ? actor.contractor : null}
            onOfferCreated={loadJobs}
          />
        )}
        {tab === 'accept' && (
          <AcceptOfferTab
            jobs={jobs}
            impersonatedCustomer={actor?.type === 'customer' ? actor.customer : null}
            selectedJob={selectedJob}
            offers={offers}
            onSelectJob={loadOffers}
            onAccepted={() => {
              setSelectedJob(null)
              setOffers([])
              loadJobs()
            }}
          />
        )}
      </div>
    </>
  )
}

function shortId(id: string) {
  return id.length > 12 ? `${id.slice(0, 8)}...` : id
}

function ImpersonationBar({ actor, onActorChange }: { actor: Actor; onActorChange: (a: Actor) => void }) {
  const [mode, setMode] = useState<'customer' | 'contractor'>('customer')
  const [customerSearch, setCustomerSearch] = useState('')
  const [contractorSearch, setContractorSearch] = useState({ id: '', name: '' })
  const [customerResults, setCustomerResults] = useState<CustomerSearchResult[]>([])
  const [contractorResults, setContractorResults] = useState<ContractorDto[]>([])
  const [loading, setLoading] = useState(false)

  const searchCustomers = async () => {
    if (!customerSearch.trim()) return
    setLoading(true)
    try {
      const term = customerSearch.trim()
      const r = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(term)
        ? await api.searchCustomers(term, undefined)
        : await api.searchCustomersByPath(term)
      setCustomerResults(r)
    } catch {
      setCustomerResults([])
    } finally {
      setLoading(false)
    }
  }

  const searchContractors = async () => {
    if (!contractorSearch.id && !contractorSearch.name) return
    setLoading(true)
    try {
      const r = await api.searchContractors(contractorSearch.id || undefined, contractorSearch.name || undefined)
      setContractorResults(r)
    } catch {
      setContractorResults([])
    } finally {
      setLoading(false)
    }
  }

  const selectCustomer = (c: CustomerSearchResult) => {
    onActorChange({ type: 'customer', customer: c })
    setCustomerResults([])
  }

  const selectContractor = (c: ContractorDto) => {
    onActorChange({ type: 'contractor', contractor: c })
    setContractorResults([])
  }

  return (
    <div className="impersonation-bar">
      <div className="impersonation-row">
        <span className="impersonation-label">Acting as:</span>
        <button
          type="button"
          className={mode === 'customer' ? 'active' : 'secondary'}
          onClick={() => setMode('customer')}
        >
          Customer
        </button>
        <button
          type="button"
          className={mode === 'contractor' ? 'active' : 'secondary'}
          onClick={() => setMode('contractor')}
        >
          Contractor
        </button>
      </div>
      {mode === 'customer' && (
        <div className="impersonation-search">
          <input
            placeholder="Search customer (last name or GUID)"
            value={customerSearch}
            onChange={(e) => setCustomerSearch(e.target.value)}
            onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), searchCustomers())}
          />
          <button type="button" onClick={searchCustomers} disabled={loading || !customerSearch.trim()}>
            Search
          </button>
          {customerResults.length > 0 && (
            <div className="impersonation-results">
              {customerResults.map((c) => (
                <button key={c.id} type="button" onClick={() => selectCustomer(c)}>
                  {c.firstName} {c.lastName}
                </button>
              ))}
            </div>
          )}
        </div>
      )}
      {mode === 'contractor' && (
        <div className="impersonation-search">
          <input
            placeholder="Contractor ID"
            value={contractorSearch.id}
            onChange={(e) => setContractorSearch((s) => ({ ...s, id: e.target.value }))}
          />
          <input
            placeholder="Contractor name"
            value={contractorSearch.name}
            onChange={(e) => setContractorSearch((s) => ({ ...s, name: e.target.value }))}
          />
          <button type="button" onClick={searchContractors} disabled={loading || (!contractorSearch.id && !contractorSearch.name)}>
            Search
          </button>
          {contractorResults.length > 0 && (
            <div className="impersonation-results">
              {contractorResults.map((c) => (
                <button key={c.id} type="button" onClick={() => selectContractor(c)}>
                  {c.name} · {c.rating}
                </button>
              ))}
            </div>
          )}
        </div>
      )}
      {actor && (
        <div className="impersonation-current">
          <strong>
            {actor.type === 'customer'
              ? `Customer: ${actor.customer.firstName} ${actor.customer.lastName}`
              : `Contractor: ${actor.contractor.name}`}
          </strong>
          <button type="button" className="secondary" onClick={() => onActorChange(null)}>
            Clear
          </button>
        </div>
      )}
    </div>
  )
}

function SearchTab() {
  const [type, setType] = useState<'customers' | 'contractors' | 'jobs'>('jobs')
  const [customers, setCustomers] = useState<CustomerSearchResult[]>([])
  const [contractors, setContractors] = useState<ContractorDto[]>([])
  const [jobs, setJobs] = useState<JobDto[]>([])
  const [customerSearch, setCustomerSearch] = useState('')
  const [contractorSearch, setContractorSearch] = useState({ id: '', name: '' })
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const searchCustomers = async () => {
    setLoading(true)
    setError(null)
    try {
      const term = customerSearch.trim()
      const r = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(term)
        ? await api.searchCustomers(term, undefined)
        : await api.searchCustomersByPath(term)
      setCustomers(r)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Search failed')
    } finally {
      setLoading(false)
    }
  }

  const searchContractors = async () => {
    setLoading(true)
    setError(null)
    try {
      const r = await api.searchContractors(
        contractorSearch.id || undefined,
        contractorSearch.name || undefined
      )
      setContractors(r)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Search failed')
    } finally {
      setLoading(false)
    }
  }

  const loadJobs = async () => {
    setLoading(true)
    setError(null)
    try {
      const r = await api.getJobs()
      setJobs(r)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to load jobs')
    } finally {
      setLoading(false)
    }
  }

  return (
    <>
      <h2>Search</h2>
      <div className="tabs" style={{ marginTop: '0.5rem' }}>
        <button
          className={type === 'customers' ? 'active' : ''}
          onClick={() => setType('customers')}
        >
          Customers
        </button>
        <button
          className={type === 'contractors' ? 'active' : ''}
          onClick={() => setType('contractors')}
        >
          Contractors
        </button>
        <button
          className={type === 'jobs' ? 'active' : ''}
          onClick={() => setType('jobs')}
        >
          Jobs
        </button>
      </div>

      {type === 'customers' && (
        <>
          <div className="search-bar">
            <input
              placeholder="GUID or last name fragment (e.g. smi)"
              value={customerSearch}
              onChange={(e) => setCustomerSearch(e.target.value)}
              onKeyDown={(e) => e.key === 'Enter' && searchCustomers()}
            />
            <button onClick={searchCustomers} disabled={loading || !customerSearch.trim()}>
              Search
            </button>
          </div>
          {customers.length > 0 && (
            <div className="card" style={{ marginTop: '1rem' }}>
              {customers.map((c) => (
                <div key={c.id} style={{ padding: '0.5rem 0', borderBottom: '1px solid var(--border)' }}>
                  <strong>{c.firstName} {c.lastName}</strong> · {shortId(c.id)}
                </div>
              ))}
            </div>
          )}
        </>
      )}

      {type === 'contractors' && (
        <>
          <div className="search-bar">
            <input
              placeholder="ID (optional)"
              value={contractorSearch.id}
              onChange={(e) => setContractorSearch((s) => ({ ...s, id: e.target.value }))}
            />
            <input
              placeholder="Name (optional)"
              value={contractorSearch.name}
              onChange={(e) => setContractorSearch((s) => ({ ...s, name: e.target.value }))}
            />
            <button onClick={searchContractors} disabled={loading || (!contractorSearch.id && !contractorSearch.name)}>
              Search
            </button>
          </div>
          {contractors.length > 0 && (
            <div style={{ marginTop: '1rem' }}>
              {contractors.map((c) => (
                <div key={c.id} className="card">
                  <strong>{c.name}</strong> · Rating: {c.rating} · {shortId(c.id)}
                </div>
              ))}
            </div>
          )}
        </>
      )}

      {type === 'jobs' && (
        <>
          <button onClick={loadJobs} disabled={loading} style={{ marginBottom: '1rem' }}>
            Load Jobs
          </button>
          {jobs.length > 0 && (
            <div style={{ marginTop: '0.5rem' }}>
              {jobs.map((j) => (
                <div key={j.id} className="card">
                  <strong>{j.description}</strong>
                  <div style={{ marginTop: '0.5rem', fontSize: '0.875rem', color: 'var(--muted)' }}>
                    Budget: ${j.budget.toLocaleString()} · Due: {new Date(j.dueDate).toLocaleDateString()} · Customer: {shortId(j.customerId)}
                    {j.acceptedOfferId && <span style={{ color: 'var(--success)' }}> · Accepted</span>}
                  </div>
                </div>
              ))}
            </div>
          )}
        </>
      )}

      {error && <p className="error">{error}</p>}
    </>
  )
}

function CreateOfferTab({ jobs, impersonatedContractor, onOfferCreated }: { jobs: JobDto[]; impersonatedContractor: ContractorDto | null; onOfferCreated: () => void }) {
  const [form, setForm] = useState({ jobId: '', contractorId: '', price: '1500' })
  const [contractorSearch, setContractorSearch] = useState({ id: '', name: '' })
  const [contractorResults, setContractorResults] = useState<ContractorDto[]>([])
  const [selectedContractor, setSelectedContractor] = useState<ContractorDto | null>(null)
  const [searching, setSearching] = useState(false)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState(false)

  const activeContractor = impersonatedContractor ?? selectedContractor

  const searchContractor = async () => {
    if (!contractorSearch.id && !contractorSearch.name) return
    setSearching(true)
    setError(null)
    try {
      const r = await api.searchContractors(
        contractorSearch.id || undefined,
        contractorSearch.name || undefined
      )
      setContractorResults(r)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Search failed')
    } finally {
      setSearching(false)
    }
  }

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    const cid = activeContractor?.id ?? form.contractorId
    if (!cid) {
      setError('Select a contractor above (Impersonation bar) or search and select one here')
      return
    }
    if (!form.jobId) {
      setError('Select a job')
      return
    }
    setLoading(true)
    setError(null)
    setSuccess(false)
    try {
      await api.createJobOffer({
        jobId: form.jobId,
        contractorId: cid,
        price: Number(form.price),
      })
      setSuccess(true)
      onOfferCreated()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to create offer')
    } finally {
      setLoading(false)
    }
  }

  const availableJobs = jobs.filter((j) => !j.acceptedOfferId)

  return (
    <>
      <h2>Create Job Offer (Contractor)</h2>
      <p style={{ marginBottom: '1rem', color: 'var(--muted)' }}>
        {impersonatedContractor
          ? `Submitting offer as ${impersonatedContractor.name}.`
          : 'Select a contractor in the "Acting as" bar above, or search below.'}
      </p>
      {!impersonatedContractor && (
        <div className="form-group" style={{ marginBottom: '1rem' }}>
          <label>Contractor (if not impersonating)</label>
          <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', marginBottom: '0.5rem' }}>
            <input
              placeholder="ID (GUID)"
              value={contractorSearch.id}
              onChange={(e) => setContractorSearch((s) => ({ ...s, id: e.target.value }))}
            />
            <input
              placeholder="Name"
              value={contractorSearch.name}
              onChange={(e) => setContractorSearch((s) => ({ ...s, name: e.target.value }))}
            />
            <button type="button" onClick={searchContractor} disabled={searching || (!contractorSearch.id && !contractorSearch.name)}>
              Search
            </button>
          </div>
          {contractorResults.length > 0 && (
            <div style={{ display: 'flex', flexDirection: 'column', gap: '0.25rem' }}>
              {contractorResults.map((c) => (
                <button
                  key={c.id}
                  type="button"
                  className={selectedContractor?.id === c.id ? 'active' : 'secondary'}
                  onClick={() => setSelectedContractor(c)}
                >
                  {c.name} · Rating: {c.rating} · {shortId(c.id)}
                </button>
              ))}
            </div>
          )}
          {selectedContractor && (
            <p style={{ marginTop: '0.5rem', fontSize: '0.875rem' }}>
              Selected: <strong>{selectedContractor.name}</strong> ({shortId(selectedContractor.id)})
            </p>
          )}
        </div>
      )}
      {activeContractor && (
        <p style={{ marginBottom: '1rem', padding: '0.5rem', background: 'var(--bg-secondary)', borderRadius: '4px' }}>
          Submitting as: <strong>{activeContractor.name}</strong>
        </p>
      )}
      <form onSubmit={submit} style={{ maxWidth: '400px' }}>
        <div className="form-group">
          <label>Job</label>
          <select
            value={form.jobId}
            onChange={(e) => setForm((f) => ({ ...f, jobId: e.target.value }))}
            required
          >
            <option value="">Select a job</option>
            {availableJobs.map((j) => (
              <option key={j.id} value={j.id}>
                {j.description} (${j.budget})
              </option>
            ))}
          </select>
        </div>
        <div className="form-group">
          <label>Your Price ($)</label>
          <input
            type="number"
            value={form.price}
            onChange={(e) => setForm((f) => ({ ...f, price: e.target.value }))}
            min="1"
            required
          />
        </div>
        <button type="submit" disabled={loading}>
          Create Offer
        </button>
      </form>
      {success && <p className="success-msg">Offer created.</p>}
      {error && <p className="error">{error}</p>}
    </>
  )
}

function PostJobTab({ impersonatedCustomer, onPosted }: { impersonatedCustomer: CustomerSearchResult | null; onPosted: () => void }) {
  const [form, setForm] = useState({
    startDate: '',
    dueDate: '',
    budget: '5000',
    description: 'Kitchen renovation',
    customerId: '',
  })
  const [customerSearch, setCustomerSearch] = useState('')
  const [customerResults, setCustomerResults] = useState<CustomerSearchResult[]>([])
  const [selectedCustomer, setSelectedCustomer] = useState<CustomerSearchResult | null>(null)
  const [searching, setSearching] = useState(false)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState(false)

  const activeCustomer = impersonatedCustomer ?? selectedCustomer

  const searchCustomer = async () => {
    if (!customerSearch.trim()) return
    setSearching(true)
    setError(null)
    try {
      const term = customerSearch.trim()
      const r = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(term)
        ? await api.searchCustomers(term, undefined)
        : await api.searchCustomersByPath(term)
      setCustomerResults(r)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Search failed')
    } finally {
      setSearching(false)
    }
  }

  const submit = async (e: React.FormEvent) => {
    e.preventDefault()
    const cid = activeCustomer?.id ?? form.customerId
    if (!cid) {
      setError('Select a customer above (Impersonation bar) or search and select one here')
      return
    }
    setLoading(true)
    setError(null)
    setSuccess(false)
    try {
      await api.createJob({
        startDate: form.startDate || new Date().toISOString().slice(0, 10),
        dueDate: form.dueDate || new Date(Date.now() + 14 * 24 * 60 * 60 * 1000).toISOString().slice(0, 10),
        budget: Number(form.budget),
        description: form.description,
        customerId: cid,
      })
      setSuccess(true)
      onPosted()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to post job')
    } finally {
      setLoading(false)
    }
  }

  return (
    <>
      <h2>Post a Job (Customer)</h2>
      <p style={{ marginBottom: '1rem', color: 'var(--muted)' }}>
        {impersonatedCustomer
          ? `Posting as ${impersonatedCustomer.firstName} ${impersonatedCustomer.lastName}.`
          : 'Select a customer in the "Acting as" bar above, or search below.'}
      </p>
      {!impersonatedCustomer && (
        <div className="form-group" style={{ marginBottom: '1rem' }}>
          <label>Customer (if not impersonating)</label>
          <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
            <input
              placeholder="Search by last name or GUID"
              value={customerSearch}
              onChange={(e) => setCustomerSearch(e.target.value)}
              onKeyDown={(e) => e.key === 'Enter' && (e.preventDefault(), searchCustomer())}
            />
            <button type="button" onClick={searchCustomer} disabled={searching || !customerSearch.trim()}>
              Search
            </button>
          </div>
          {customerResults.length > 0 && (
            <div style={{ marginTop: '0.5rem', display: 'flex', flexDirection: 'column', gap: '0.25rem' }}>
              {customerResults.map((c) => (
                <button
                  key={c.id}
                  type="button"
                  className={selectedCustomer?.id === c.id ? 'active' : 'secondary'}
                  onClick={() => setSelectedCustomer(c)}
                >
                  {c.firstName} {c.lastName} · {shortId(c.id)}
                </button>
              ))}
            </div>
          )}
          {selectedCustomer && (
            <p style={{ marginTop: '0.5rem', fontSize: '0.875rem' }}>
              Selected: <strong>{selectedCustomer.firstName} {selectedCustomer.lastName}</strong> ({shortId(selectedCustomer.id)})
            </p>
          )}
        </div>
      )}
      {activeCustomer && (
        <p style={{ marginBottom: '1rem', padding: '0.5rem', background: 'var(--bg-secondary)', borderRadius: '4px' }}>
          Posting as: <strong>{activeCustomer.firstName} {activeCustomer.lastName}</strong>
        </p>
      )}
      <form onSubmit={submit} style={{ maxWidth: '400px' }}>
        <div className="form-group">
          <label>Description</label>
          <textarea
            value={form.description}
            onChange={(e) => setForm((f) => ({ ...f, description: e.target.value }))}
            required
          />
        </div>
        <div className="form-group">
          <label>Budget ($)</label>
          <input
            type="number"
            value={form.budget}
            onChange={(e) => setForm((f) => ({ ...f, budget: e.target.value }))}
            min="1"
            required
          />
        </div>
        <div className="form-group">
          <label>Start Date</label>
          <input
            type="date"
            value={form.startDate}
            onChange={(e) => setForm((f) => ({ ...f, startDate: e.target.value }))}
          />
        </div>
        <div className="form-group">
          <label>Due Date</label>
          <input
            type="date"
            value={form.dueDate}
            onChange={(e) => setForm((f) => ({ ...f, dueDate: e.target.value }))}
          />
        </div>
        <button type="submit" disabled={loading}>
          Post Job
        </button>
      </form>
      {success && <p className="success-msg">Job posted successfully.</p>}
      {error && <p className="error">{error}</p>}
    </>
  )
}

function AcceptOfferTab({
  jobs,
  impersonatedCustomer,
  selectedJob,
  offers,
  onSelectJob,
  onAccepted,
}: {
  jobs: JobDto[]
  impersonatedCustomer: CustomerSearchResult | null
  selectedJob: JobDto | null
  offers: JobOfferDto[]
  onSelectJob: (jobId: string) => void
  onAccepted: () => void
}) {
  const customerId = impersonatedCustomer?.id ?? selectedJob?.customerId ?? ''
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [success, setSuccess] = useState(false)

  const jobsToShow = impersonatedCustomer
    ? jobs.filter((j) => j.customerId === impersonatedCustomer.id && !j.acceptedOfferId)
    : jobs.filter((j) => !j.acceptedOfferId)

  const accept = async (offerId: string) => {
    if (!selectedJob || !customerId) {
      setError(impersonatedCustomer ? 'Select a job you own' : 'Select a job first. Impersonate as Customer above to accept as owner.')
      return
    }
    setLoading(true)
    setError(null)
    setSuccess(false)
    try {
      await api.acceptOffer(offerId, customerId)
      setSuccess(true)
      onAccepted()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Failed to accept offer')
    } finally {
      setLoading(false)
    }
  }

  return (
    <>
      <h2>Accept a Job Offer (Customer)</h2>
      <p style={{ marginBottom: '1rem', color: 'var(--muted)' }}>
        {impersonatedCustomer
          ? `Accepting as ${impersonatedCustomer.firstName} ${impersonatedCustomer.lastName}. Only your jobs are shown.`
          : 'Select a customer in the "Acting as" bar to accept offers as that job owner. Only jobs you own can be accepted.'}
      </p>

      {(impersonatedCustomer || selectedJob) && (
        <div className="form-group" style={{ maxWidth: '400px', marginBottom: '1rem', padding: '0.5rem', background: 'var(--bg-secondary)', borderRadius: '4px' }}>
          <label style={{ fontSize: '0.75rem' }}>
            {impersonatedCustomer ? 'Acting as' : 'Job owner'}
          </label>
          <p style={{ margin: 0, fontFamily: 'monospace', fontSize: '0.8rem' }}>
            {impersonatedCustomer ? `${impersonatedCustomer.firstName} ${impersonatedCustomer.lastName} (${shortId(customerId)})` : selectedJob?.customerId}
          </p>
        </div>
      )}

      <h3 style={{ fontSize: '1rem', marginBottom: '0.5rem' }}>Select Job</h3>
      <p style={{ fontSize: '0.875rem', color: 'var(--muted)', marginBottom: '0.5rem' }}>
        {impersonatedCustomer ? 'Your jobs with offers' : 'Jobs with offers (no accepted offer yet)'}
      </p>
      <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem', marginBottom: '1.5rem' }}>
        {jobsToShow.map((j) => (
            <button
              key={j.id}
              className={selectedJob?.id === j.id ? 'active' : 'secondary'}
              onClick={() => onSelectJob(j.id)}
            >
              {j.description.slice(0, 30)}…
            </button>
          ))}
      </div>

      {selectedJob && (
        <>
          <h3 style={{ fontSize: '1rem', marginBottom: '0.5rem' }}>Offers for: {selectedJob.description}</h3>
          {offers.length === 0 ? (
            <p style={{ color: 'var(--muted)' }}>No offers yet for this job.</p>
          ) : (
            <div style={{ marginTop: '0.5rem' }}>
              {offers.map((o) => (
                <div key={o.id} className="card" style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                  <span>Contractor {o.contractorId} · ${o.price.toLocaleString()}</span>
                  <button className="success" onClick={() => accept(o.id)} disabled={loading}>
                    Accept
                  </button>
                </div>
              ))}
            </div>
          )}
        </>
      )}

      {success && <p className="success-msg">Offer accepted.</p>}
      {error && <p className="error">{error}</p>}
    </>
  )
}
