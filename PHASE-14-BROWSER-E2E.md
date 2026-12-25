# Phase 14 — Browser End-to-End Tests

## Scope
Adds Playwright browser tests for real customer-facing page flows. Tests intentionally stop before submitting an order or changing inventory.

### Covered browser scenarios
- Storefront hero and catalogue render.
- Add a product to the cart and open the cart drawer.
- Account login/registration controls and minimum password length.
- Anonymous checkout is prompted to authenticate.
- Wishlist displays the authentication requirement.
- Admin page shows authentication controls rather than exposing protected data.

## Local execution
Start the application and database first, then run:

```powershell
npm install
npx playwright install chromium
$env:WEB_BASE_URL = "http://127.0.0.1:3000"
npm run test:browser
```

The full suite is:

```powershell
npm run test:all
```

`test:all` requires the app to be running because it includes live HTTP and browser tests.

## CI
The Docker end-to-end job starts an isolated SQL Server/API/Web stack, runs HTTP smoke checks, installs Chromium, and executes the browser suite. The stack is removed after the job.

## Safety and scope boundaries
- Browser tests do not create real customer accounts, place orders, charge payment methods, upload prescriptions, or alter stock.
- This is browser-level coverage of the listed journeys, not exhaustive cross-browser, accessibility, load, or regulatory validation.
- Third-party payment, messaging, and Stimulsoft integrations remain disabled until a provider and valid credentials/license are supplied.
