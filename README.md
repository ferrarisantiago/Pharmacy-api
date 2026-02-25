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
- Supervisor admin management (medications soft-delete/restore, user role assignment, activate/deactivate)
- Supervisor date-range reports (UTC calendar date range)
- Stock movement audit trail (sales, adjustments, purchases/cancellations-ready)
- Supplier management and medication-to-supplier assignment
- Purchase Orders (Supervisor) with receive/cancel workflow and stock increment on receive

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
  - `Supervisor`: admin medications/users + reports (and access to storage workflows/reports)

### Development Demo Users (seeded in Development only)

- `pharmacist@local` / `Password123!` (Role: `Pharmacist`)
- `storage@local` / `Password123!` (Role: `Storage`)
- `supervisor@local` / `Password123!` (Role: `Supervisor`)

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
- `Supervisor` role:
  - `Admin`: manage medications (create/update/soft-delete/restore) and users (create, role change, activate/deactivate)
  - `Suppliers`: manage supplier records and assign medications to suppliers
  - `Purchase Orders`: create pending orders for suppliers and mark as received/cancelled
  - `Users`: manage user roles and activation state
  - `Reports`: view today's storage report plus UTC date-range report
  - `Medications -> Stock History`: view stock movements and apply manual stock adjustments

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

## Reporting (Supervisor)

- `GET /api/storage/reports/today` is also available to `Supervisor`
- `GET /api/admin/reports/range?from=YYYY-MM-DD&to=YYYY-MM-DD` (Supervisor only)
- `from` and `to` are interpreted as UTC calendar dates, inclusive
- Range report includes only `Delivered` orders with `DeliveredAt` within the UTC date range (Pending/Cancelled excluded)

Example request:

```http
GET /api/admin/reports/range?from=2026-02-20&to=2026-02-24
Authorization: Bearer <supervisor-jwt>
```

## Admin Endpoints (Supervisor)

Medication management (`Code` is validated as unique across all medications, including soft-deleted rows):

- `GET /api/admin/medications?query=ibuprofen&includeDeleted=true`
- `POST /api/admin/medications`
- `PUT /api/admin/medications/{id}`
- `DELETE /api/admin/medications/{id}` (soft delete -> sets `IsDeleted=true`)
- `POST /api/admin/medications/{id}/restore`
- Medication create/update supports optional `supplierId`
- Stock changes made through medication create/update are recorded as `Adjustment` movements

Stock movement / adjustment:

- `GET /api/medications/{id}/movements` (Supervisor only)
- `POST /api/medications/{id}/adjust` (Supervisor only)
- Stock movements are stored in `StockMovements` with UTC timestamps and user audit info

Example adjustment request:

```http
POST /api/medications/1/adjust
Authorization: Bearer <supervisor-jwt>
Content-Type: application/json

{
  "quantity": -3,
  "notes": "Manual recount correction"
}
```

User management:

- `GET /api/admin/users`
- `POST /api/admin/users`
- `PUT /api/admin/users/{id}/role`
- `POST /api/admin/users/{id}/deactivate`
- `POST /api/admin/users/{id}/activate`
- Deactivated users receive `403 Forbidden` on login with message `User is deactivated.`

Supplier management (Supervisor):

- `GET /api/suppliers`
- `POST /api/suppliers`
- `PUT /api/suppliers/{id}`
- `DELETE /api/suppliers/{id}` (soft delete via `IsActive=false`)

Purchase Orders (Supervisor):

- `GET /api/purchase-orders`
- `POST /api/purchase-orders`
- `PUT /api/purchase-orders/{id}/receive`
- `PUT /api/purchase-orders/{id}/cancel`
- Marking a purchase order as `Received` increases stock and creates `StockMovement` entries of type `Purchase`

Example create purchase order request:

```http
POST /api/purchase-orders
Authorization: Bearer <supervisor-jwt>
Content-Type: application/json

{
  "supplierId": "<supplier-guid>",
  "items": [
    { "medicationId": 9, "quantity": 20 }
  ]
}
```

Example create supplier request:

```http
POST /api/suppliers
Authorization: Bearer <supervisor-jwt>
Content-Type: application/json

{
  "name": "Northside Pharma Supply",
  "contactPerson": "Maya Chen",
  "email": "orders@northside.example",
  "phone": "+1-555-0100"
}
```

## Frontend Login (JWT)

The frontend calls secured API endpoints and includes the JWT token automatically after login.

Demo users:

- `pharmacist@local` / `Password123!`
- `storage@local` / `Password123!`
- `supervisor@local` / `Password123!`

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
- `GET /api/storage/orders/1` (Storage-only, pending orders only; returns 404 if not pending/not found)
- `POST /api/storage/orders/1/deliver`
- `POST /api/storage/orders/1/cancel`
- `GET /api/storage/reports/today`
- `GET /api/admin/medications`
- `POST /api/admin/medications`
- `PUT /api/admin/medications/{id}`
- `DELETE /api/admin/medications/{id}`
- `POST /api/admin/medications/{id}/restore`
- `GET /api/admin/users`
- `POST /api/admin/users`
- `PUT /api/admin/users/{id}/role`
- `POST /api/admin/users/{id}/deactivate`
- `POST /api/admin/users/{id}/activate`
- `GET /api/medications/{id}/movements`
- `POST /api/medications/{id}/adjust`
- `GET /api/suppliers`
- `POST /api/suppliers`
- `PUT /api/suppliers/{id}`
- `DELETE /api/suppliers/{id}`
- `GET /api/purchase-orders`
- `POST /api/purchase-orders`
- `PUT /api/purchase-orders/{id}/receive`
- `PUT /api/purchase-orders/{id}/cancel`
- `GET /api/admin/reports/range?from=YYYY-MM-DD&to=YYYY-MM-DD`

## Notes

- Apply EF Core migrations before running the API.
- The frontend calls the API directly using `VITE_API_BASE_URL` (Swagger is not required for UI usage).
- Reporting "today" uses the server UTC date.
- Date-range reporting also uses UTC calendar dates (`from`/`to` inclusive, end boundary handled as next-day exclusive in UTC).
