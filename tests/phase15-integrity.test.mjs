import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const read = (path) => readFile(new URL(path, import.meta.url), 'utf8');

test('checkout uses a serializable transaction and validates stock before deduction', async () => {
  const source = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/OrdersController.cs');
  assert.match(source, /BeginTransactionAsync\(System\.Data\.IsolationLevel\.Serializable\)/);
  assert.match(source, /product\.StockQuantity\s*<\s*pair\.Value/);
  assert.match(source, /product\.StockQuantity\s*-=\\s*pair\.Value|product\.StockQuantity\s*-=\s*pair\.Value/);
  assert.match(source, /RequiresPrescription/);
  assert.match(source, /PaymentMethod.*CashOnDelivery/s);
});

test('return requests are owner-scoped, limited to completed orders and quantity-bounded', async () => {
  const source = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/ReturnsController.cs');
  assert.match(source, /BeginTransactionAsync\(IsolationLevel\.Serializable\)/);
  assert.match(source, /x\.Id == request\.OrderId && x\.UserId == UserId/);
  assert.match(source, /order\.Status != "Completed"/);
  assert.match(source, /alreadyRequested \+ line\.Quantity > selected\[line\.OrderItemId\]\.Quantity/);
  assert.match(source, /item\.Status != "Requested"/);
});

test('returned stock is quarantined before release to saleable inventory', async () => {
  const source = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/ReturnsController.cs');
  assert.match(source, /RETURNS-QUARANTINE/);
  assert.match(source, /ReturnQuarantine/);
  assert.match(source, /ApprovedRestock/);
  assert.match(source, /ReturnReleased/);
  assert.match(source, /ret\.Status = "Restocked"/);
  assert.match(source, /Authorize\(Roles = "Admin"\)\]\s*\n\s*public async Task<IActionResult> ReleaseQuarantined/);
});

test('prescription upload validates size, extension and file signature', async () => {
  const source = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/PrescriptionsController.cs');
  assert.match(source, /MaxBytes=5\s*\*\s*1024\s*\*\s*1024/);
  assert.match(source, /Allowed=\{".jpg",".jpeg",".png",".pdf"\}/);
  assert.match(source, /DetectType\(file\)/);
  assert.match(source, /0x25&&b\[1\]==0x50&&b\[2\]==0x44&&b\[3\]==0x46/);
  assert.match(source, /0x89&&b\[1\]==0x50&&b\[2\]==0x4e&&b\[3\]==0x47/);
});

test('prescription review and download are restricted to pharmacy staff', async () => {
  const admin = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/AdminController.cs');
  const prescriptions = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/PrescriptionsController.cs');
  assert.match(admin, /\[Authorize\(Roles = "Admin,Pharmacist"\)\]/);
  assert.match(admin, /item\.Status != "Submitted"/);
  assert.match(prescriptions, /\[Authorize\(Roles="Admin,Pharmacist"\)\]\[HttpGet\("\{id:int\}\/download"\)\]/);
});

test('accounting operations create two-sided entries and journal lines use decimal precision', async () => {
  const finance = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/FinanceController.cs');
  const db = await read('../backend/src/Ashkan.Pharmacy.Infrastructure/PharmacyDbContext.cs');
  assert.match(finance, /Debit\s*=/);
  assert.match(finance, /Credit\s*=/);
  assert.match(finance, /request\.Lines/);
  assert.match(finance, /if \(debit != credit\) return BadRequest/);
  assert.match(db, /Entity<JournalLine>\(\)\.Property\(x=>x\.Debit\)\.HasPrecision\(18,2\)/);
  assert.match(db, /Entity<JournalLine>\(\)\.Property\(x=>x\.Credit\)\.HasPrecision\(18,2\)/);
});

test('privileged inventory changes and audit log endpoints require administrator authorization', async () => {
  const admin = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/AdminController.cs');
  const returns = await read('../backend/src/Ashkan.Pharmacy.Api/Controllers/ReturnsController.cs');
  assert.match(admin, /\[Authorize\(Roles = "Admin"\)\]\s*\n\s*\[HttpPut\("products\/\{id:int\}\/inventory"\)\]/);
  assert.match(returns, /\[ApiController, Authorize\(Roles = "Admin"\), Route\("api\/admin\/audit"\)\]/);
});


test('backup restore helper verifies first and gates destructive restore to a named test database', async () => {
  const script = await read('../scripts/backup-restore-check.ps1');
  assert.match(script, /RESTORE VERIFYONLY/);
  assert.match(script, /RestoreToDisposableDatabase/);
  assert.match(script, /test\|qa\|sandbox/i);
  assert.match(script, /REPLACE, CHECKSUM/);
  assert.match(script, /Verification-only mode/);
});
