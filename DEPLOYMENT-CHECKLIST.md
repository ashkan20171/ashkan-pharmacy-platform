# Ashkan Pharmacy — Deployment Checklist

## Before publishing
- [ ] Use a dedicated SQL Server database and a least-privilege SQL login.
- [ ] Back up the database and verify a restore on a separate environment.
- [ ] Apply Phase 4, 5, 6, 7, 8 and 9 SQL upgrade scripts in order to an existing Phase 3 database.
- [ ] Configure JWT secret, issuer, audience and database connection through a secret manager/environment variables.
- [ ] Set `Cors__Origins__0` (and additional indexed entries if needed) to exact HTTPS frontend origins.
- [ ] Configure TLS at the application or trusted ingress. Enable HSTS only after HTTPS is fully enforced.
- [ ] Configure trusted forwarded headers for the actual reverse proxy before using client-IP-based rate limiting.
- [ ] Set `ASPNETCORE_ENVIRONMENT=Production`; schema auto-creation is intentionally disabled outside Development.
- [ ] Confirm `/health/ready` returns 200 from the deployment environment.
- [ ] Rotate bootstrap administrator credentials and remove bootstrap secrets after provisioning.
- [ ] Configure centralized logs, alerting, retention, access control and incident response.
- [ ] Configure encrypted private storage, malware scanning, retention and deletion workflows for prescriptions.
- [ ] Complete penetration testing, dependency scanning, restore testing and load testing.
- [ ] Verify legal/regulatory requirements for pharmacy operations in the target jurisdiction.

## Integrations requiring owner credentials and selection
- Payment collection and refunds: choose provider, country, currency, merchant account, signed webhook contract and reconciliation rules.
- Email/SMS: choose provider, sender identity, templates, consent and opt-out policy.
- Stimulsoft: supply licensed packages, license key and approved `.mrt` templates.

Do not enable a payment or notification integration using placeholder credentials or simulated success callbacks.


## Phase 10 additions
- [ ] Configure `API_INTERNAL_URL` as a server-only environment variable.
- [ ] Use HTTPS at the reverse proxy and verify the session cookie has `Secure`, `HttpOnly`, and `SameSite=Strict`.
- [ ] Set unique production database/JWT secrets; never commit `.env`.
- [ ] Use a licensed SQL Server edition appropriate to production.
- [ ] Run and verify a database backup, then perform a restore drill.
- [ ] Run `scripts/smoke-test.ps1` after deployment.
- [ ] Establish an EF Core migration baseline before automated schema upgrades.

## Phase 11 release gates

- Run `npm test` and require all security contract tests to pass.
- Build the web image; its Docker build runs `npm test` before `next build`.
- Verify `/api/health` returns HTTP 200 after API and SQL Server are ready.
- Verify state-changing BFF calls include the same-origin `Origin` header; cross-site and missing-Origin writes are rejected.
- Verify expired sessions are cleared and return HTTP 401 from the BFF.
- Verify API role authorization independently; never trust roles returned by the browser session endpoint.


## Phase 16 production gates
- [ ] Target .NET 10 LTS and keep SDK/runtime packages on supported patches.
- [ ] Create and review an EF Core production migration baseline; do not rely on EnsureCreated in Production.
- [ ] Provision the SQL application login separately from `sa`; grant only required database permissions.
- [ ] Use `docker-compose.production.yml`; expose only Nginx 80/443 publicly.
- [ ] Install valid TLS chain/private key under `deploy/nginx/certs` without committing them.
- [ ] Persist and back up both SQL Server data and prescription file storage.
- [ ] Verify JSON logs, rotation, monitoring, alerts and secret redaction.
- [ ] Run staging smoke tests, backup/restore drill and rollback rehearsal before go-live.
