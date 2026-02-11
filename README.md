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

- **appsettings.json**: `ConnectionStrings:Marketplace` (default: SQLite `marketplace.db`), `Urls` (default: `http://localhost:5202`)

### UI (AMCS.UI)

- **.env**: `NEXT_PUBLIC_API_URL=http://localhost:5202` — API base URL for the frontend (CORS must allow the UI origin)

---

## Scripts (AMCS.UI)

| Command | Description |
|---------|-------------|
| `npm run dev` | Start Next.js dev server |
| `npm run build` | Build for production |
| `npm run start` | Run production build |
| `npm run start:api` | Start AMCS API from UI folder (`cd ../AMCS && dotnet run`) |

---

## Todos
- Outbox pattern with Queuing behind api for job posting, creating offers, and accepting offers to scale for Load leveling and horizontal scaling

---

## Troubleshooting

| Issue | Solution |
|-------|----------|
| "Cannot reach AMCS API" | Ensure the API is running on port 5202. Start with `dotnet run --project AMCS`. |
| Re-seed fails (file locked) | Stop the running API process first, then run `dotnet run --project AMCS -- --reseed`. |
| Wrong API URL | Set `NEXT_PUBLIC_API_URL` in `AMCS.UI/.env` to match your API base URL. |
