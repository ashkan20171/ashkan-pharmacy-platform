# Ashkan Pharmacy — Phase 10

## What changed

- Browser authentication tokens are no longer stored in `sessionStorage` or exposed in JavaScript responses.
- Next.js acts as a same-origin Backend-for-Frontend (BFF): `/api/session` performs login/register/logout and stores the API JWT in an `HttpOnly`, `SameSite=Strict` cookie; `/api/backend/*` forwards requests server-side with the bearer token.
- Mutating BFF requests validate the `Origin` host when present and reject `Sec-Fetch-Site: cross-site` requests.
- Frontend API calls now use same-origin `/api/backend/api/...` paths. The API origin is configured server-side with `API_INTERNAL_URL`.
- Added multi-stage Docker builds, Docker Compose for SQL Server/API/web, a health smoke test and a verified SQL Server backup script.

## Local development

1. Start SQL Server and configure `backend/src/Ashkan.Pharmacy.Api/appsettings.Development.json` or User Secrets.
2. Start the API on `http://localhost:5001` (the API HTTPS redirect is disabled by default; use HTTPS at the public reverse proxy in production).
3. Copy `.env.example` to `.env.local` and set `API_INTERNAL_URL=http://localhost:5001`.
4. Run `npm install` and `npm run dev`.
5. Open `http://localhost:3000`. The browser communicates only with the Next.js origin.

For HTTPS-only API hosting, set `Security__EnableHttpsRedirection=true` only when the API itself is directly exposed over HTTPS. In the recommended reverse-proxy topology, terminate TLS at the proxy and keep the API on a private network.

## Docker deployment

1. Copy `.env.example` to `.env` and set strong unique values for `MSSQL_SA_PASSWORD`, `JWT_SECRET` (at least 32 bytes), and `PUBLIC_ORIGIN`.
2. Build and start with `docker compose up -d --build`. The default `DATABASE_ENSURE_CREATED_ON_STARTUP=true` bootstraps a brand-new empty database through EF Core `EnsureCreated`; after the first successful initialization, set it to `false` and recreate the API container. This is not a schema migration mechanism.
3. The default SQL Server Express edition has resource and database-size limits; select an edition that matches the deployment and its license. The Compose database volume is persistent. Existing installations must run the ordered SQL upgrade scripts for phases 4–10 after taking a backup. Do not assume EF `EnsureCreated` upgrades an existing database; it does not.
4. Put a TLS reverse proxy (for example Caddy or Nginx) in front of port 3000. The API is private to the Compose network; TLS terminates at the proxy. Do not expose SQL Server or the API port publicly. Configure the proxy to redirect HTTP to HTTPS and emit HSTS.
5. After initializing a brand-new database using the documented schema bootstrap procedure, keep automatic schema creation disabled and use versioned migrations for future changes. This repository still requires a formal EF Core migration baseline before unattended production schema upgrades.

## Backup and recovery

Run `scripts/backup-sqlserver.ps1` from PowerShell with the SQL Server container name and SA password. The script runs `BACKUP DATABASE` with CHECKSUM, then `RESTORE VERIFYONLY`, and copies the `.bak` file to the host. Store backups off-host and encrypt them. Periodically test a full restore to a separate database/server; a verified backup is not a substitute for a restore drill.

Example:

```powershell
.\scripts\backup-sqlserver.ps1 -SaPassword $env:MSSQL_SA_PASSWORD -Container 'ashkan-pharmacy-db-1'
.\scripts\smoke-test.ps1 -WebUrl 'http://localhost:3000' -ApiUrl 'http://localhost:5001'
```

## Security notes

- The session cookie is `HttpOnly`, `SameSite=Strict`, path `/`, and `Secure` in production. Serve production only over HTTPS.
- Role data returned by `/api/session` is for UI presentation only. The ASP.NET API remains the authorization authority; every protected API endpoint must retain its `[Authorize]`/role policy.
- Configure a reverse proxy request-size limit for prescription uploads and rate-limit the BFF routes at the edge as well as the API.
- Rotate JWT and database secrets. Never commit `.env`, credentials, certificates, or production backups.
- For multiple web replicas, use a shared distributed session/revocation strategy if immediate logout/revocation is required. Current logout clears the browser cookie; it does not revoke an already-issued JWT before expiry.

## Provider integrations not activated

No live payment gateway, SMS/email provider, or Stimulsoft runtime is configured by this phase. They require a selected provider, credentials, webhook signing/verification details, and (for Stimulsoft) the licensed package/runtime. Online payment remains disabled; cash on delivery remains the available checkout method. Do not mark a payment as paid based only on a browser redirect.
