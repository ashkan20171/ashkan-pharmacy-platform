# Ashkan Pharmacy Backend – Phase 2

Backend for the Ashkan Pharmacy Next.js storefront. Target: **.NET 8 / ASP.NET Core Web API / SQL Server**.

## Architecture

- `Ashkan.Pharmacy.Domain`: core entities
- `Ashkan.Pharmacy.Application`: API contracts / DTOs
- `Ashkan.Pharmacy.Infrastructure`: EF Core SQL Server, Identity, database seeding
- `Ashkan.Pharmacy.Api`: controllers, JWT authentication, Swagger, CORS

## Requirements

- .NET 8 SDK
- SQL Server 2019+ or SQL Server Express / LocalDB
- Visual Studio 2022 (ASP.NET and web development workload)

## Configure secrets (PowerShell, from backend folder)

```powershell
cd src/Ashkan.Pharmacy.Api
dotnet user-secrets init
dotnet user-secrets set "Jwt:Secret" "REPLACE-WITH-A-RANDOM-SECRET-AT-LEAST-32-BYTES"
dotnet user-secrets set "BootstrapAdmin:Email" "admin@your-domain.example"
dotnet user-secrets set "BootstrapAdmin:Password" "REPLACE-WITH-A-STRONG-UNIQUE-PASSWORD"
dotnet user-secrets set "BootstrapAdmin:FullName" "Ashkan Administrator"
```

Set a production-grade connection string through `ConnectionStrings__DefaultConnection`. To provision the first administrator, also set `BootstrapAdmin:Email`, `BootstrapAdmin:Password` and optionally `BootstrapAdmin:FullName` as user-secrets. The bootstrap admin is created only when both email and password are configured. Never commit JWT keys, admin passwords, database passwords, or prescription files.

## Run with Visual Studio

1. Open `Ashkan.Pharmacy.sln`.
2. Set `Ashkan.Pharmacy.Api` as Startup Project.
3. Configure the `Jwt:Secret` user secret.
4. Verify SQL Server LocalDB is installed, or change `ConnectionStrings:DefaultConnection`.
5. Run (F5). Swagger opens at `https://localhost:7001/swagger`.

## Run with CLI

```powershell
cd backend
dotnet restore Ashkan.Pharmacy.sln
dotnet run --project src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj
```

Health: `GET /health`

## API endpoints

| Method | Endpoint | Access |
|---|---|---|
| POST | `/api/auth/register` | Public |
| POST | `/api/auth/login` | Public |
| GET | `/api/categories` | Public |
| GET | `/api/products?search=&categoryId=&page=1&pageSize=20&sort=price-asc` | Public |
| GET | `/api/products/{id}` | Public |
| POST | `/api/products` | Admin |
| DELETE | `/api/products/{id}` | Admin (soft delete) |
| POST | `/api/orders` | Authenticated customer |
| GET | `/api/orders/mine` | Authenticated customer |
| POST | `/api/prescriptions` (multipart field `file`) | Authenticated customer |
| GET | `/api/prescriptions/mine` | Authenticated customer |
| GET | `/api/prescriptions/{id}/download` | Admin / Pharmacist |

## Database

On startup the API creates the initial database schema with EF Core `EnsureCreated` and seeds baseline roles, categories and sample products. This keeps the starter runnable without generated migration files. Before production, switch to migrations and commit the generated migration. To generate it, first replace `EnsureCreatedAsync()` in `DatabaseSeeder.cs` with `MigrateAsync()`, then run:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.11
dotnet ef migrations add InitialCreate --project src/Ashkan.Pharmacy.Infrastructure/Ashkan.Pharmacy.Infrastructure.csproj --startup-project src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj --output-dir Data/Migrations
dotnet ef database update --project src/Ashkan.Pharmacy.Infrastructure/Ashkan.Pharmacy.Infrastructure.csproj --startup-project src/Ashkan.Pharmacy.Api/Ashkan.Pharmacy.Api.csproj
```

The migration files should be committed. Do not mix `EnsureCreated` and migrations in the same deployed database; take a backup and plan the migration transition.

## Frontend connection

Set `NEXT_PUBLIC_API_URL=https://localhost:7001` in the Next.js `.env.local`. The storefront can then use `/api/products` and `/api/categories`. For local HTTPS development, trust the ASP.NET Core dev certificate (`dotnet dev-certs https --trust`).

## Security / production checklist

- Configure a strong JWT secret via a secret manager and rotate it; access tokens currently expire after 30 minutes.
- Configure HTTPS, restrictive CORS origins, rate limiting, account lockout, email verification, refresh-token strategy and audit logging before production.
- Prescription uploads are authenticated, size-limited, extension-checked and signature-checked; files are stored outside `wwwroot` with random server-side names. Production should use private object storage, malware scanning, encryption at rest, retention/deletion policy, audit trail and explicit consent.
- Do not use sample product data as real medicine listings. Prescription medicines are blocked from direct order creation pending pharmacist review.
- Payment gateway, shipping integration, pharmacist workflow UI and regulatory approval are not included in this phase.
