# Ashkan Pharmacy — Phase 9: Production Readiness

## Implemented
- API-wide IP-based rate limit (180 requests/minute) and stricter authentication limit (5 attempts/5 minutes).
- ASP.NET Core Identity lockout after 5 failed password attempts for 15 minutes; login now uses `SignInManager` so lockout is actually enforced.
- Successful and failed authentication events are recorded in the existing audit table without storing passwords or raw request bodies.
- API security headers, production HSTS, exact-origin CORS validation, and generic exception responses with trace IDs.
- `/health` liveness endpoint and `/health/ready` database-readiness endpoint.
- Database schema creation is no longer automatic in production. `EnsureCreated` is opt-in for Development only; production must use a reviewed SQL upgrade/migration process.
- Next.js security response headers and `poweredByHeader: false`.

## Configuration
Set secrets outside source control:

```powershell
cd backend/src/Ashkan.Pharmacy.Api
dotnet user-secrets set "Jwt:Secret" "A-RANDOM-SECRET-AT-LEAST-32-BYTES"
dotnet user-secrets set "Jwt:Issuer" "AshkanPharmacy"
dotnet user-secrets set "Jwt:Audience" "AshkanPharmacy.Client"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR-SQL-SERVER-CONNECTION-STRING"
```

For production, set environment variables / secret-manager entries for `Jwt__Secret`, `Jwt__Issuer`, `Jwt__Audience`, `ConnectionStrings__DefaultConnection`, and `Cors__Origins__0`. Set exact HTTPS frontend origins only. Do not enable wildcard origins with credentials.

## Database upgrade
No new application tables were added in Phase 9. Authentication audit events reuse the existing `AuditEvents` table from Phase 8. Run `backend/database/phase9-upgrade.sql` after Phase 8 to validate the table and add a query index. Ensure the Phase 4 through Phase 8 database upgrades have been applied first. Back up the database before applying any upgrade scripts. See `DEPLOYMENT-CHECKLIST.md` before publishing.

## Operational endpoints
- `GET /health`: process liveness.
- `GET /health/ready`: SQL Server connectivity readiness (503 when unavailable).

## Important deployment requirements not bundled
- Configure trusted reverse-proxy forwarded headers before relying on client IP rate-limit partitions behind a proxy/load balancer.
- Terminate HTTPS at a trusted ingress and configure HSTS only when all subdomains support HTTPS.
- Add a real payment provider only after provider, country, currency, merchant credentials and signed callback contract are selected. This phase does not simulate successful payments or refunds.
- Configure a real email/SMS provider and verified sender before enabling account verification or outbound notifications; no credentials are embedded.
- Stimulsoft .NET/JS packages, license, viewer/designer and `.mrt` templates must be supplied by the license owner. This phase does not claim Stimulsoft is installed.
- Prescription files still require private encrypted object storage, malware scanning, retention/deletion policy, access audit and jurisdictional privacy review.
- Before public launch, migrate browser token storage to a BFF + HttpOnly/Secure/SameSite cookies and CSRF protection. This phase keeps the existing JWT client contract for compatibility.
- Use EF Core migrations for production schema lifecycle. `EnsureCreated` must not be used to evolve an existing database.

## Verification
The source was reviewed and JavaScript syntax is checked separately. This environment does not include the .NET SDK or a SQL Server instance, so compile, migration, API integration, payment and database tests must be run in Visual Studio/staging before release.
