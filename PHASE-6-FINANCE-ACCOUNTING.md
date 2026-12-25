# Ashkan Pharmacy — Phase 6: Finance & Accounting

## Included
- Double-entry chart of accounts and journal ledger.
- Debit/credit balance validation on manual journal API.
- Expense entry against cash/bank.
- Supplier payment and customer receipt settlement entries.
- Purchase receipt auto-posting: debit purchase cost, credit supplier payable.
- Completed cash-on-delivery sale auto-posting: debit cash, credit sales income.
- Finance summary and printable admin views.

## Existing database upgrade
Run `backend/database/phase6-upgrade.sql` after Phase 4 and Phase 5 upgrade scripts. Do not rely on `EnsureCreated` to alter an existing database.

## API
All endpoints are Admin-only under `/api/admin/finance`:
- `GET accounts`, `POST accounts`
- `GET entries`
- `GET summary`
- `POST expenses`
- `POST settlements`
- `POST entries`

## Important limitations
This is a base accounting ledger. It does not yet include statutory VAT/tax, COGS matching, bank statement reconciliation, automatic online-payment posting, accounting period close, or country-specific compliance. Stimulsoft report data endpoints are available through summary and journal data; the licensed Stimulsoft runtime and viewer/designer are not bundled.
