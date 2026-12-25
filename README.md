# Ashkan Pharmacy

بازطراحی و مهاجرت وب‌سایت داروخانه از HTML/CSS/JavaScript به Next.js با رابط فارسی RTL.

## اجرا

```bash
npm install
npm run dev
```

سپس `http://localhost:3000` را باز کنید.

برای ساخت نسخه Production:

```bash
npm run build
npm start
```

## امکانات پیاده‌سازی‌شده

- رابط واکنش‌گرا با طراحی تازه و زبان فارسی/RTL
- کاتالوگ نمونه محصولات، دسته‌بندی، جستجو و مرتب‌سازی قیمت
- سبد خرید تعاملی با تغییر تعداد، حذف اقلام و نگهداری در `localStorage`
- انتخاب فایل نسخه با اعتبارسنجی فرمت و حجم
- متادیتای پایه SEO، Open Graph، canonical، robots و sitemap
- داده ساختاریافته Schema.org از نوع Pharmacy
- رعایت `prefers-reduced-motion` و اصول اولیه دسترس‌پذیری

## نکات مهم پیش از انتشار تجاری

این پروژه در حال حاضر **Frontend demo** است. اطلاعات محصول و قیمت‌ها نمونه‌اند. سبد خرید فقط در مرورگر ذخیره می‌شود. فایل نسخه انتخاب‌شده به سرور ارسال نمی‌شود. پرداخت، حساب کاربری، موجودی، سفارش واقعی، ارسال، پنل داروساز و API هنوز پیاده‌سازی نشده‌اند.

برای بهره‌برداری واقعی باید بک‌اند امن، پایگاه داده، احراز هویت، مدیریت موجودی و سفارش، درگاه پرداخت، ذخیره‌سازی خصوصی نسخه‌ها، کنترل دسترسی، ثبت رویداد و سیاست حفظ حریم خصوصی اضافه شود. عرضه و فروش دارو و رسیدگی به نسخه باید با مجوزها و الزامات قانونی محل فعالیت انجام شود. از قرار دادن اطلاعات حساس بیمار در نسخه نمایشی خودداری کنید.

## تنظیم دامنه برای SEO

متغیر محیطی `NEXT_PUBLIC_SITE_URL` را در محیط استقرار روی آدرس نهایی سایت تنظیم کنید؛ مقدار پیش‌فرض `https://example.com` صرفاً placeholder است.

## فاز دوم: بک‌اند و دیتابیس

- Backend: ASP.NET Core Web API (.NET 8)
- Database: SQL Server + Entity Framework Core
- Backend solution: `backend/Ashkan.Pharmacy.sln` (قابل باز شدن در Visual Studio 2022)
- API docs: `https://localhost:7001/swagger` در محیط Development
- API health: `https://localhost:7001/health`

ابتدا بک‌اند را طبق `backend/README.md` اجرا کنید، سپس `.env.example` را به `.env.local` کپی کنید. کاتالوگ Next.js در صورت دسترس بودن API از محصولات دیتابیس استفاده می‌کند و در صورت قطع بودن API به داده‌های نمونه بازمی‌گردد. ارسال نسخه و ثبت سفارش API به احراز هویت نیاز دارند؛ رابط ورود/پرداخت در فاز بعدی متصل می‌شود.

## فاز سوم: پنل مدیریت و داروساز

مسیر پنل: `/admin`

- ورود با API موجود `/api/auth/login` و کنترل نقش‌های `Admin` و `Pharmacist`
- داشبورد شاخص‌ها، فروش روز، سفارش‌های اخیر و موجودی کم
- جستجوی محصولات و به‌روزرسانی موجودی (فقط Admin)
- مشاهده سفارش‌ها و تغییر گردش وضعیت
- فهرست نسخه‌ها، دریافت فایل محافظت‌شده و ثبت نتیجه بررسی (Admin/Pharmacist)

برای ایجاد مدیر اولیه، مقادیر زیر را در User Secrets پروژه API تنظیم کنید:
```powershell
dotnet user-secrets set "BootstrapAdmin:Email" "admin@example.com"
dotnet user-secrets set "BootstrapAdmin:Password" "A-Strong-Unique-Password-123!"
dotnet user-secrets set "BootstrapAdmin:FullName" "Ashkan Administrator"
```
این مقادیر فقط هنگام راه‌اندازی دیتابیس/Seeder خوانده می‌شوند. گذرواژه واقعی را در مخزن یا فایل appsettings قرار ندهید.

پنل مدیریت در این نسخه از access token در `sessionStorage` مرورگر استفاده می‌کند؛ برای انتشار عمومی بهتر است احراز هویت به الگوی BFF با کوکی HttpOnly و CSRF protection منتقل شود.

## فاز چهارم: تجربه مشتری و تجارت الکترونیک

### مسیرهای رابط کاربری
- `/account` ورود، ثبت‌نام، پروفایل، نشانی‌ها، سفارش‌ها و اعلان‌ها
- `/checkout` تسویه‌حساب، انتخاب نشانی، کد تخفیف و ثبت سفارش
- `/account/orders/[id]` جزئیات سفارش
- `/wishlist` علاقه‌مندی‌ها
- `/admin` مدیریت کدهای تخفیف نیز به منوی مدیریت اضافه شده است.

### APIهای جدید
- `GET/PUT /api/customer/profile`
- `GET/POST /api/customer/addresses`
- `DELETE /api/customer/addresses/{id}`
- `GET /api/customer/notifications`
- `PATCH /api/customer/notifications/{id}/read`
- `GET/POST /api/wishlist`
- `POST/DELETE /api/wishlist/{productId}`
- `POST /api/coupons/validate`
- `GET /api/payments/methods`
- `GET /api/payments/mine`
- `GET /api/orders/{id}`

### پایگاه داده
اگر دیتابیس قبلی وجود دارد، فایل `backend/database/phase4-upgrade.sql` را در SQL Server Management Studio روی دیتابیس Ashkan Pharmacy اجرا کنید. در دیتابیس تازه، Seeder با مدل فعلی جدول‌ها را ایجاد می‌کند. در محیط عملیاتی، قبل از انتشار باید این تغییرات به EF Core Migrations رسمی تبدیل و روی staging آزمایش شوند.

### پرداخت
در این نسخه «پرداخت هنگام تحویل» قابل استفاده است. پرداخت آنلاین عمداً غیرفعال است و تراکنش موفق ساختگی تولید نمی‌کند. برای فعال‌سازی آن باید درگاه موردنظر (مثلاً Stripe یا ارائه‌دهنده محلی)، کشور/ارز تسویه و کلیدهای پذیرنده مشخص شوند؛ سپس callback امضاشده، بررسی server-to-server و idempotency پیاده‌سازی شود.

### راه‌اندازی فرانت‌اند
```bash
npm install
npm run dev
```
برای ثبت سفارش، ابتدا حساب مشتری بسازید یا وارد شوید. دسترسی API از طریق JWT موجود انجام می‌شود.

## Phase 5 — Inventory & Procurement

Phase 5 adds multi-warehouse inventory, suppliers, purchase orders, batch and expiry tracking, low-stock/expiry alerts, stock movement audit, and a printable sales/purchasing report. Existing databases must run `backend/database/phase5-upgrade.sql` after the Phase 4 upgrade. See `PHASE-5-INVENTORY-OPERATIONS.md` for details and API routes.

## Phase 6 — Finance & Accounting

Phase 6 adds a double-entry accounting foundation to the pharmacy administration area:

- Chart of accounts for assets, liabilities, equity, income and expenses.
- Balanced journal entries (debit must equal credit), account balances and a journal ledger.
- Expense recording with automatic debit to general expenses and credit to the selected cash/bank account.
- Supplier payment and customer receipt settlement entries.
- Automatic accounting entry when a purchase receipt is finalized (purchase cost / supplier payable).
- Automatic cash-sale entry when a cash-on-delivery order is completed (cash / sales income).
- Period summary for income, expenses, net result, asset/liability movement and entry count.

### Database upgrade
For an existing Phase 5 database, execute `backend/database/phase6-upgrade.sql` after `phase4-upgrade.sql` and `phase5-upgrade.sql`. For a new database, the startup seeder creates the default chart of accounts.

### Finance API
All routes require an Admin JWT role:
- `GET /api/admin/finance/accounts`
- `POST /api/admin/finance/accounts`
- `GET /api/admin/finance/entries`
- `GET /api/admin/finance/summary?from=2026-01-01&to=2026-01-31`
- `POST /api/admin/finance/expenses`
- `POST /api/admin/finance/settlements`
- `POST /api/admin/finance/entries` (manual balanced journal)

### Reporting integration
The finance summary and journal endpoints provide structured report data suitable for Stimulsoft. The Stimulsoft runtime/package and license are not bundled; add the licensed Stimulsoft .NET and JavaScript viewer/designer packages before enabling native `.mrt` report rendering. Browser printing remains available in the admin UI.

### Accounting scope note
This phase is a foundational ledger, not a complete tax-compliant general ledger. Purchase receipts and completed COD sales are posted automatically. Online payment settlement, tax/VAT, inventory COGS recognition, bank reconciliation, period closing, and jurisdiction-specific statutory reports require further configuration and a later phase.

## Phase 7 — Advanced Financial Operations

See `PHASE-7-ADVANCED-OPERATIONS.md` for tax profiles, employee/payroll management, journal posting, bank statement reconciliation, report data endpoints, and the SQL Server upgrade script (`backend/database/phase7-upgrade.sql`). The admin workspace is available at `/admin/operations` after signing in.


## Phase 8 — FIFO, returns and audit controls

- FIFO cost layers are created from received purchase orders and consumed at checkout in oldest-first order.
- Sale cost allocations are stored per order line; legacy stock without cost history is explicitly flagged as estimated/unknown.
- Customer return requests are available from completed order details. Admin/Pharmacist can approve or reject; approved goods enter quarantine and require an Admin inspection release before returning to saleable inventory.
- Refunds remain pending until a real payment-provider refund workflow is connected.
- Admin pages: `/admin/phase8` for returns, FIFO valuation and audit events.
- Run `backend/database/phase8-upgrade.sql` after the Phase 4–7 scripts on an existing database.
- See `PHASE-8-INTEGRITY-FIFO-RETURNS.md` for API payloads and operational limitations.


## Phase 9 — Production Readiness

Phase 9 adds API and authentication rate limiting, Identity lockout, authentication audit events, API/Next.js security headers, database readiness checks, and production-safe schema startup behavior. See `PHASE-9-PRODUCTION-READINESS.md` for deployment configuration and remaining external integrations. No new SQL tables are introduced; Phase 8 `AuditEvents` is reused. Run `backend/database/phase9-upgrade.sql` after Phase 8 for schema validation and an audit-query index. See `DEPLOYMENT-CHECKLIST.md`.


## Phase 10 — Secure BFF and deployment

- JWT access tokens are held in an HttpOnly SameSite cookie by the Next.js server; browser code no longer reads/stores bearer tokens.
- Browser API requests use same-origin `/api/backend/*` proxy routes. Configure `API_INTERNAL_URL` only on the server.
- Added Docker Compose (SQL Server Express by default), production Dockerfiles, health checks, PowerShell smoke tests, and verified SQL Server backup tooling.
- See `docs/PHASE-10-DEPLOYMENT-AND-SECURITY.md` before deploying.
- Payment gateway, SMS/email, and Stimulsoft remain provider/license-dependent and are not represented as live integrations.

## Phase 11 — Session hardening and release quality

- Strict Origin and Fetch Metadata checks protect session mutation and BFF write requests.
- Expired/malformed JWT sessions are cleared at the BFF boundary.
- `/api/health` reports end-to-end readiness through the Next.js-to-API-to-database chain.
- Run the automated security contract tests with `npm test`.
- Decoded role claims are display hints only; all authorization remains enforced by the API.
- See `PHASE-11-SECURITY-QUALITY.md` for operational notes.

## Phase 12 — Release Quality Gate

- Automated security regression tests and release validation scripts.
- GitHub Actions workflow for Node tests, .NET 8 build, and Docker Compose validation.
- See `PHASE-12-RELEASE-QUALITY.md` for local execution and external integration prerequisites.


## Phase 13 — End-to-End Validation

- Live HTTP smoke tests for storefront, readiness, catalogue, categories and access boundaries.
- Docker-based integration job in GitHub Actions.
- Run `npm run test:release` and `npm run test:e2e:smoke` against a running stack.
- See `PHASE-13-END-TO-END-VALIDATION.md`.


## Phase 14 — Browser End-to-End Tests

- Playwright tests for storefront, cart, account, anonymous checkout, wishlist and admin access.
- Docker CI job installs Chromium and runs browser scenarios against the isolated stack.
- Browser tests intentionally do not submit orders or mutate stock.
- See `PHASE-14-BROWSER-E2E.md`.


## Phase 15 — Integrity & Recovery Assurance

Added source-contract checks for checkout concurrency safeguards, returns/quarantine, prescription validation, accounting structure and role boundaries. Includes a guarded SQL Server backup verification / disposable-test-database restore script. See `PHASE-15-INTEGRITY-RECOVERY.md`.

## Phase 16 — Production Deployment & DevOps

Production Compose behind Nginx/TLS, .NET 10, persistent prescription storage, JSON API logs, trusted proxy forwarding, health endpoints and a restricted SQL application login. Go-live remains gated on a reviewed EF Core migration baseline and real TLS certificates. See `PHASE-16-PRODUCTION-DEPLOYMENT.md`.
"# ashkan-pharmacy-platform" 
