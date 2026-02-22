# Pharmacy Management System

Pharmacy Management System is a full-stack application for managing medications and pharmacy order fulfillment. It includes an ASP.NET Core Web API backend and a React + Vite frontend.

## Features

- Search medications (paginated)
- View medication details
- Create orders
- Storage can deliver orders and reduce stock

## Tech Stack

- ASP.NET Core Web API (.NET 9)
- Entity Framework Core
- SQLite
- React + TypeScript
- Vite

## Repository Structure

- `src/PharmacyApi` - ASP.NET Core Web API backend
- `frontend` - React + Vite frontend
- `README.md` - project documentation

## Setup

### Backend

```bash
cd src/PharmacyApi
dotnet ef database update
dotnet run
```

### Frontend

```bash
cd frontend
npm install
npm run dev
```

## Environment Variables

Create `frontend/.env` with:

```env
VITE_API_BASE_URL=http://localhost:5186
```

Replace `5186` if your API runs on a different port.

## Example API Endpoints

- `GET /api/medications?query=amox&page=1&pageSize=10`
- `GET /api/medications/1`
- `POST /api/orders`
- `GET /api/orders/1`
- `GET /api/storage/orders?status=Pending`
- `POST /api/storage/orders/1/deliver`

## Notes

- Apply EF Core migrations before running the API.
- The frontend calls the API directly using `VITE_API_BASE_URL` (Swagger is not required for UI usage).
