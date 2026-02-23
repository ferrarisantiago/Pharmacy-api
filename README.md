# Pharmacy Management System

Pharmacy Management System is a full-stack application for managing medications and pharmacy order fulfillment. It includes an ASP.NET Core Web API backend and a React + Vite frontend.

## Features

- Search medications (paginated)
- View medication details
- Create orders
- Storage can deliver pending orders and reduce stock
- Storage can cancel pending orders (soft cancel; cancelled orders remain visible in order history)
- Low stock indicator (backend threshold + frontend warning)
- Storage daily reports (today delivered counts + top-selling medications)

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
# create frontend/.env from frontend/.env.example and set VITE_API_BASE_URL
npm run dev
```

## Environment Variables

Create `frontend/.env` with:

```env
VITE_API_BASE_URL=http://localhost:5186
```

Replace `5186` if your API runs on a different port.

For API development, `src/PharmacyApi/appsettings.Development.json` includes a dev JWT secret (`Jwt:Secret`).
Change it before any non-local use.

## Authentication (JWT + Roles)

- `POST /api/auth/login` returns a JWT token
- Swagger supports JWT via the `Authorize` button
- Roles:
  - `Pharmacist`: medication endpoints + order creation + viewing own orders
  - `Storage`: storage pending orders + deliver/cancel + reports

### Development Demo Users (seeded in Development only)

- `pharmacist@local` / `Password123!` (Role: `Pharmacist`)
- `storage@local` / `Password123!` (Role: `Storage`)

## Frontend Usage

- Open the Vite app (default `http://localhost:5173`)
- Login first with a demo user (see below)
- `Pharmacist` role:
  - `Search`: search medications, inspect details, add items to cart
  - `Cart`: adjust quantities and send order to the API
  - `My Orders`: filter by `All | Pending | Delivered | Cancelled` and inspect order details
- `Storage` role:
  - `Storage`: view pending orders and either `Deliver` (decrements stock) or `Cancel` (soft cancel, no stock decrement)
  - `Reports`: view today's delivered order totals and top-selling medications

## Order Cancellation Behavior

- Endpoint: `POST /api/storage/orders/{id}/cancel` (Storage role only)
- Allowed only when order status is `Pending`
- Sets `status = Cancelled`, `CancelledAt` (UTC), and optional `CancelledReason`
- Does not decrement stock
- Returns `409 Conflict` with message `Only pending orders can be cancelled.` when status is not `Pending`
- Cancelled orders remain visible in `Pharmacist -> My Orders`

Example request:

```http
POST /api/storage/orders/1/cancel
Content-Type: application/json
Authorization: Bearer <storage-jwt>

{
  "cancelledReason": "Supplier delay"
}
```

## Low Stock Indicator

- Backend stores `Medication.MinimumStockLevel` (default `5`)
- Medication list/details responses include `minimumStockLevel`
- Frontend shows `Low stock` / `Stock is low` when `stockQuantity <= minimumStockLevel`

## Reporting (Storage)

- Endpoint: `GET /api/storage/reports/today` (Storage role only)
- Returns delivered orders count, total delivered quantity, and top 10 medications for today
- `today` is calculated using the server's UTC date (`DateTime.UtcNow`)
- Only `Delivered` orders with `DeliveredAt` on the UTC date are included (Pending/Cancelled excluded)

Example request:

```http
GET /api/storage/reports/today
Authorization: Bearer <storage-jwt>
```

## Frontend Login (JWT)

The frontend calls secured API endpoints and includes the JWT token automatically after login.

Demo users:

- `pharmacist@local` / `Password123!`
- `storage@local` / `Password123!`

Make sure `frontend/.env` exists and points to the running API:

```env
VITE_API_BASE_URL=http://localhost:5186
```

## Example API Endpoints

- `GET /api/medications?query=amox&page=1&pageSize=10`
- `GET /api/medications/1`
- `POST /api/orders`
- `GET /api/orders/my`
- `GET /api/orders/1`
- `GET /api/storage/orders`
- `POST /api/storage/orders/1/deliver`
- `POST /api/storage/orders/1/cancel`
- `GET /api/storage/reports/today`

## Notes

- Apply EF Core migrations before running the API.
- The frontend calls the API directly using `VITE_API_BASE_URL` (Swagger is not required for UI usage).
- Reporting "today" uses the server UTC date.
