# Ashkan Pharmacy — Phase 5: Inventory & Procurement

## Delivered
- Multi-warehouse master data and supplier directory.
- Purchase-order drafts with product, quantity, unit cost, batch number and optional expiry date.
- Receiving a purchase order atomically increases product stock, updates/creates its batch, and records stock movements. A received purchase order cannot be received twice.
- Batch/expiry register, 90-day expiry and expired-stock alerts, low-stock alerts, and movement history.
- Sales/purchase summary endpoint and printable admin report.
- Admin-only mutations for warehouses, suppliers, purchase orders, receiving and stock adjustments; Admin/Pharmacist can view inventory and reports.

## Upgrade an existing Phase 4 database
Run `backend/database/phase5-upgrade.sql` in SQL Server Management Studio after `phase4-upgrade.sql`, then restart the API. The script creates the Phase 5 tables and a `MAIN` warehouse if absent. For a brand-new database, the startup seeder creates the main warehouse.

## API
- `/api/admin/inventory/warehouses`
- `/api/admin/inventory/suppliers`
- `/api/admin/inventory/purchase-orders` and `/{id}/receive`
- `/api/admin/inventory/batches`, `/movements`, `/alerts`, `/adjust`
- `/api/admin/inventory/reports/summary`

## Important operational notes
- Product `StockQuantity` remains the storefront aggregate. Batch quantities are tracked by product, warehouse and batch number; unbatched corrections are recorded as adjustments.
- Purchase receiving and manual adjustments use serializable database transactions and append stock-movement records.
- Expiry dates are informational alerts. They do not automatically dispose of stock or authorize dispensing. Pharmacy staff must verify and follow applicable local rules.
- The report endpoint is report-ready and the admin screen supports browser printing. Stimulsoft runtime integration is not bundled because the project does not contain a configured Stimulsoft package/license or report server credentials. A licensed Stimulsoft deployment can consume the report endpoint in a subsequent integration step.
- Run the SQL upgrade before deploying against the existing Phase 4 database; `EnsureCreated` does not migrate existing schemas.
