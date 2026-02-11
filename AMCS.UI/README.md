# AMCS Marketplace UI

Next.js 16 frontend for the AMCS Job Marketplace API.

## Run

1. **Start the API** (from repo root):
   ```bash
   dotnet run --project AMCS
   ```
   API runs at http://localhost:5202.

2. **Start the UI**:
   ```bash
   npm install
   npm run dev
   ```
   UI runs at http://localhost:3000.

## Configuration

Create `.env` with:
```
NEXT_PUBLIC_API_URL=http://localhost:5202
```

## Features

- **Impersonation** – Simulate acting as a Customer or Contractor via the "Acting as" bar.
- **Search** – Customers (by last name or GUID), Contractors (by ID/name), Jobs.
- **Post Job** – Create a job as a customer.
- **Create Offer** – Submit a bid (price) as a contractor for a job.
- **Accept Offer** – Customer accepts a contractor's offer.

## Scripts

| Command | Description |
|---------|-------------|
| `npm run dev` | Start dev server |
| `npm run build` | Build for production |
| `npm run start` | Run production build |
| `npm run start:api` | Start the AMCS API (`cd ../AMCS && dotnet run`) |

See the main [README](../README.md) for full documentation.
