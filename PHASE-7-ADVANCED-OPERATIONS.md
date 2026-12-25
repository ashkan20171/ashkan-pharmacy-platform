# Ashkan Pharmacy — Phase 7: Advanced Financial Operations

## Delivered
- Tax profiles with configurable rates, default selection, and a server-side tax calculator endpoint.
- Employee directory and monthly payroll drafts with gross, deductions, and net amounts.
- Payroll posting creates a balanced double-entry journal voucher. Posting is transactional and only Draft runs can be posted.
- Bank statement line import with duplicate reference protection and reconciliation against an existing journal entry. Reconciliation checks the exact amount, direction, and financial account before marking a line reconciled.
- Report-data endpoint for `profit-loss` and `journal`, intended as a structured data source for Stimulsoft.
- Admin UI at `/admin/operations`, linked from the main admin sidebar.

## Database upgrade
For an existing Phase 6 database, execute `backend/database/phase7-upgrade.sql` after the Phase 4, 5 and 6 upgrade scripts. The script is designed to be re-runnable.

## API routes (Admin role)
- `GET/POST /api/admin/operations/tax-profiles`
- `POST /api/admin/operations/tax/calculate`
- `GET/POST /api/admin/operations/employees`
- `GET/POST /api/admin/operations/payroll`
- `POST /api/admin/operations/payroll/{id}/post`
- `GET/POST /api/admin/operations/bank-lines`
- `POST /api/admin/operations/bank-lines/{id}/reconcile`
- `GET /api/admin/operations/report-data?report=profit-loss|journal`

## Accounting behavior and limitations
- Payroll posting debits gross payroll expense and credits net payroll payable plus payroll deductions payable. Actual payroll payment is a separate cash/bank settlement and is not automatically recorded by posting the payroll run.
- Bank statement import currently accepts individual normalized rows; it does not parse bank-specific CSV/Excel formats or connect directly to a bank API.
- Tax profiles and tax calculation are provided, but tax is not automatically applied to checkout invoices. Tax rules, exemptions, rounding and reporting vary by jurisdiction and require configuration and review by a qualified local accountant.
- No statutory payroll calculation is performed. Gross and deductions are entered by an authorized operator; country-specific social insurance, income tax, benefits and payslip rules are not inferred.
- Stimulsoft report data endpoints are included. Stimulsoft runtime, viewer, MRT templates and licensing are not bundled; install the official package and configure a valid license before enabling server-side rendering.
- Product-level COGS / FIFO or weighted-average valuation is not implemented in this phase; inventory batches contain unit cost but do not yet drive automated sales cost recognition.

## Verification
The ZIP package should be integrity-checked after creation. The .NET 8 backend and Next.js frontend still require local restore/build and integration testing against the target SQL Server instance. No claim of successful runtime compilation or database migration execution is made here.
