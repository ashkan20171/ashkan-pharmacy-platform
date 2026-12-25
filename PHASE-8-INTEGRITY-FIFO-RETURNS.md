# Ashkan Pharmacy — Phase 8

## Scope
- FIFO acquisition-cost layers are created when purchase orders are received.
- Checkout consumes the oldest available cost layers first, decreases associated batch quantities, and records cost allocations per order item.
- Legacy opening stock without cost history remains sellable for compatibility, but its cost allocation is explicitly marked `CostEstimated` with zero/unknown cost. Do not use this as a final statutory COGS value; load verified opening layers first.
- Sales returns can be requested by the customer for completed orders. Admin/Pharmacist can approve to quarantine or reject. Only an Admin can release quarantined items to saleable stock after physical inspection.
- Refund approval is a pending workflow state; this phase does not initiate a payment-provider refund.
- Audit events are recorded for return request, decision, and release. Admin can query the audit feed.

## API
- `GET /api/returns/mine`
- `POST /api/returns` — `{ "orderId": 1, "reason": "...", "lines": [{ "orderItemId": 1, "quantity": 1 }] }`
- `GET /api/returns/admin?status=Requested` — Admin/Pharmacist
- `POST /api/returns/admin/{id}/decision` — `{ "decision": "Approve|Reject", "restock": true, "note": "..." }`
- `POST /api/returns/admin/{id}/release` — Admin only; run only after physical inspection.
- `GET /api/admin/inventory/fifo/valuation` — Admin only.
- `GET /api/admin/audit` — Admin only.

## Database upgrade
Run `backend/database/phase8-upgrade.sql` after all prior upgrade scripts on an existing Phase 7 database. Back up the database first. `EnsureCreated` does not upgrade existing databases.

## Operational controls and limitations
- The return quarantine warehouse is intentionally separate from saleable stock. Approved returns do not increase sellable stock until an Admin releases them after inspection.
- The application does not automatically refund money; integrate a payment provider and a verified refund callback before marking a transaction refunded.
- FIFO layers are created for receipts made after this phase is installed. Existing stock requires verified opening cost layers; do not infer historical costs from retail prices.
- This is operational cost tracking, not a jurisdiction-specific tax/accounting certification.
- Existing roles remain `Admin`, `Pharmacist`, and `Customer`; return decisions are limited to Admin/Pharmacist, while release and audit access are Admin-only.
