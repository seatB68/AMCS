# AMCS Marketplace

A marketplace for outsourcing jobs to subcontractors, built with a C# REST API and a Next.js frontend.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- [Node.js 18+](https://nodejs.org/) (for the UI)
- npm (bundled with Node.js)

## Quick Start

### 1. Start the API

From the repository root:

```bash
dotnet run --project AMCS
```

The API runs at **http://localhost:5202**. Swagger UI: http://localhost:5202/swagger

### 2. Start the UI

In a new terminal:

```bash
cd AMCS.UI
npm install
npm run dev
```

The UI runs at **http://localhost:3000**.

### 3. Use the app

1. Open http://localhost:3000
2. Use the **"Acting as"** bar to impersonate a Customer or Contractor (search and select one)
3. **Customer**: Post jobs, accept offers
4. **Contractor**: Search jobs, create offers with your price

---

## Seeding

On first run, the API seeds the database automatically:
- **1,000,000 customers** (distinct names)
- **100,000 contractors** (distinct names)
- **1 sample job** (linked to the first customer)

### Re-seed (fresh data)

Stop the API (Ctrl+C), then:

```bash
dotnet run --project AMCS -- --reseed
```

This deletes the database, runs migrations, and seeds data. The process then exits. Start the API again with `dotnet run --project AMCS`.

---

## Architecture

| Project | Description |
|---------|-------------|
| **AMCS** | ASP.NET Core Web API (controllers, validation) |
| **AMCS.Infrastructure** | EF Core, SQLite, repositories, services, caching |
| **AMCS.UI** | Next.js 16 + React frontend |
| **AMCS.Tests** | NUnit unit tests, API tests, Playwright E2E |

### API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/customers?id=&lastName=` | Search customers by ID or last name |
| GET | `/customers/{search}` | Search by GUID or last name fragment (e.g. `/customers/smi`) |
| POST | `/customers` | Create customer |
| GET | `/contractors?id=&name=` | Search contractors |
| POST | `/contractors` | Create contractor |
| GET | `/jobs` | List jobs |
| POST | `/jobs` | Create job (customer) |
| GET | `/joboffers/job/{jobId}` | List offers for a job |
| POST | `/joboffers` | Create offer (contractor) |
| POST | `/joboffers/accept` | Accept offer (customer) |

---

## Configuration

### API (AMCS)

- **appsettings.json**:
  - `ConnectionStrings:Marketplace` (default: SQLite `marketplace.db`)
  - `ConnectionStrings:Redis` (optional; when empty, uses in-memory LRU cache)
  - `ConnectionStrings:ServiceBus` (optional; Azure Service Bus connection string for outbox events)
  - `ConnectionStrings:Storage` (optional; Azure Storage connection string — use `UseDevelopmentStorage=true` with [Azurite](#local-queue-azurite) to replicate production queue behavior locally)
  - `ConnectionStrings:RabbitMQ` (optional; `amqp://...` when ServiceBus/Storage not configured)
  - `ServiceBus:QueueName` (default: `amcs-outbox-events`) — queue for outbox events (create in Azure Portal first)
  - `Storage:QueueName` (default: `amcs-job-offers`) — Azure Storage Queue for JobOffer / Accept JobOffer events
  - `Urls` (default: `http://localhost:5202`)
  - `LruCache:CustomerCapacity` (default: 10,000) — LRU cache size for customers
  - `LruCache:ContractorCapacity` (default: 5,000) — LRU cache size for contractors

### UI (AMCS.UI)

- **.env**: `NEXT_PUBLIC_API_URL=http://localhost:5202` — API base URL for the frontend (CORS must allow the UI origin)

---

## Local Queue (Azurite)

To replicate production queue behavior locally for **posting jobs**, **job offers**, and **accepting offers**:

1. **Start Azurite** (required — the API will fail to publish if Azurite isn't running):

   ```bash
   docker compose up -d
   ```

2. **Run the API** (default config uses `UseDevelopmentStorage=true` → Azurite):

   ```bash
   dotnet run --project AMCS
   ```

3. Post a job or create/accept an offer — commands are **queued** (API returns 202). A background consumer reads the queue and **persists** to the DB. Poll GET `/jobs/{id}` or refresh the list until the entity appears (typically within a few seconds).

**Verify messages**: Use [Azure Storage Explorer](https://azure.microsoft.com/products/storage/storage-explorer/) and connect to Azurite (DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:10000/devstoreaccount1;QueueEndpoint=http://127.0.0.1:10001/devstoreaccount1). Queue: `amcs-job-offers`.

---

## Scripts (AMCS.UI)

| Command | Description |
|---------|-------------|
| `npm run dev` | Start Next.js dev server |
| `npm run build` | Build for production |
| `npm run start` | Run production build |
| `npm run start:api` | Start AMCS API from UI folder (`cd ../AMCS && dotnet run`) |

---

## Tests

### AMCS.Tests (NUnit)

```bash
# Stop the AMCS API first (it locks DLLs), then:
dotnet test AMCS.Tests
```

| Test class | Description |
|------------|-------------|
| **JobOfferServiceTests** | Unit tests for `JobOfferService` – GetById, GetByJobId, Create, Update, Delete, AcceptOffer (13 tests, mocked repositories) |
| **JobsApiTests** | API integration tests – GET /jobs, GET /jobs/{id} via `WebApplicationFactory`, uses `appsettings.Testing.json` and `test_marketplace.db` |
| **HomePageE2ETests** | Playwright E2E (2 tests, `[Explicit]`). Requires AMCS.UI running. Run: `dotnet test AMCS.Tests --filter "FullyQualifiedName~E2E"` |

### AMCS.UI (Playwright)

```bash
cd AMCS.UI
npm run test
```

Runs 20 E2E tests against the Next.js UI with code coverage (monocart-reporter). Uses API mocks; no backend required.

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "Cannot reach AMCS API" | Ensure the API is running on port 5202. Start with `dotnet run --project AMCS`. |
| Re-seed fails (file locked) | Stop the running API process first, then run `dotnet run --project AMCS -- --reseed`. |
| Tests fail to build (file locked) | Stop the running AMCS API process first. |
| Wrong API URL | Set `NEXT_PUBLIC_API_URL` in `AMCS.UI/.env` to match your API base URL. |
