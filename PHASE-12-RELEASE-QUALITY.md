# Phase 12 — Release Quality Gate

## Scope
This phase adds repeatable release validation rather than pretending that third-party services are live without provider credentials.

### Included
- Expanded Node.js security regression tests for origin validation, Fetch Metadata, JWT expiry, display-role extraction, BFF cookie flags, auth-route isolation, and health-check behavior.
- GitHub Actions workflow with frontend tests, .NET 8 restore/build, and Docker Compose validation.
- PowerShell release gate for Windows/Visual Studio-oriented workflows.
- npm scripts: `test:release` and `check:release`.

## Run locally (Windows)
From the repository root:

```powershell
npm install
npm run test:release
dotnet restore backend/Ashkan.Pharmacy.sln
dotnet build backend/Ashkan.Pharmacy.sln --configuration Release
docker compose config --quiet
```

Or run the combined gate:

```powershell
.\scripts\release-check.ps1
```

## External integrations: explicit readiness boundary
No payment provider, SMS/email vendor, or Stimulsoft license was supplied. Therefore this phase does not fabricate successful transactions, send messages to fake endpoints, or claim a live Stimulsoft viewer. Production activation still requires:
1. Payment provider selection, merchant credentials, signed webhook verification, replay protection, idempotency, and sandbox/live tests.
2. Email/SMS vendor selection, credentials, sender verification, delivery callbacks, and retry policy.
3. Valid Stimulsoft package/license and approved deployment model.

## Database
No schema change is required in this phase; no database upgrade script is needed.

## Verification notes
The Node tests can run without the Next.js server because they validate pure security helpers and inspect the BFF/health route contracts. The CI workflow performs the actual .NET build and Docker Compose validation. A green local Node test run does not imply the backend or external integrations were tested.
