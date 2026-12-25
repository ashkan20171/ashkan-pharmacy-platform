# Phase 13 — End-to-End Validation

## Included
- Live HTTP smoke tests for storefront HTML, web/API/database readiness, public catalogue, public categories, anonymous admin rejection, and authentication-proxy isolation.
- GitHub Actions Docker integration job that starts SQL Server, API and web, waits for readiness, runs the smoke suite, and tears down the stack.

## Local execution
Start the stack, then run:

```powershell
$env:WEB_BASE_URL = "http://localhost:3000"
npm run test:e2e:smoke
```

Static security tests: `npm run test:release`.
Both suites: `npm run test:all`.

## Boundaries
These are live HTTP smoke tests, not full browser-based Playwright coverage. No payment, SMS/email, or Stimulsoft provider is activated without vendor credentials and a valid license. Passing checks cover only the listed routes and status contracts; they do not certify regulatory compliance or full production readiness.
