# Ashkan Pharmacy — Phase 3

## Delivered
- `/admin` management interface with role-aware login (Admin / Pharmacist).
- Dashboard summary: active products, orders, pending orders, pending prescriptions, low stock, customers and today's gross order total.
- Product inventory listing/search and stock update restricted to Admin.
- Order listing and status workflow updates.
- Prescription queue, protected file download and review decision (approve/reject) for Admin and Pharmacist.
- Admin API endpoints under `/api/admin`.

## First administrator
Set these secrets on the API project before its first run:
```powershell
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com"
dotnet user-secrets set "BootstrapAdmin:Password" "A-Strong-Unique-Password-123!"
dotnet user-secrets set "BootstrapAdmin:FullName" "Ashkan Administrator"
```
Use a unique password. Never commit secrets.

## Run
1. Open `backend/Ashkan.Pharmacy.sln` in Visual Studio 2022.
2. Configure `ConnectionStrings:DefaultConnection` and JWT settings using User Secrets.
3. Run the API profile (HTTPS 7001 / HTTP 5001).
4. In the frontend, set `NEXT_PUBLIC_API_URL=https://localhost:7001`.
5. Run `npm install` then `npm run dev`; open `/admin`.

## API additions
- `GET /api/admin/dashboard`
- `GET /api/admin/products?search=...`
- `PUT /api/admin/products/{id}/inventory` (Admin)
- `GET /api/admin/orders`
- `PATCH /api/admin/orders/{id}/status`
- `GET /api/admin/prescriptions`
- `PATCH /api/admin/prescriptions/{id}/review`
- `GET /api/admin/prescriptions/{id}/file`

## Important production hardening
The admin UI currently keeps the short-lived access token in `sessionStorage`. Before public production deployment, migrate to a Backend-for-Frontend session using HttpOnly/Secure/SameSite cookies plus CSRF protection, add audit logs, rate limiting, robust file scanning/private object storage, and EF Core migrations. Prescription review must be performed by an appropriately licensed pharmacist and follow local pharmacy law. This delivery has not been runtime-built here: .NET SDK is unavailable in this environment and npm dependency installation did not complete.
