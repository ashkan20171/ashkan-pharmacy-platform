# Ashkan Pharmacy — Phase 16: Production Deployment & DevOps

## تحویل‌های این فاز
- انتقال Backend به .NET 10 و اجرای API در کانتینر non-root.
- Compose مجزای Production با شبکه داخلی، SQL Server و API خصوصی، وب داخلی و Nginx به‌عنوان تنها ورودی عمومی.
- TLS termination، redirect از HTTP به HTTPS، headerهای امنیتی و محدودیت حجم آپلود.
- Forwarded Headers فقط از Proxy مورد اعتماد با IP ثابت `172.30.0.10`.
- لاگ JSON برای API، rotation لاگ کانتینرها و health endpointهای liveness/readiness.
- Volume پایدار برای فایل‌های نسخه پزشکی و SQL Server.
- Login اختصاصی SQL برای برنامه به‌جای استفاده از `sa` در connection string.
- Preflight استقرار که Secretها، گواهی TLS و وجود EF Core migrations را بررسی می‌کند.

## پیش‌نیازهای Production
1. Docker Engine و Docker Compose v2.
2. دامنه عمومی و گواهی TLS معتبر.
3. فایل‌های گواهی در `deploy/nginx/certs/fullchain.pem` و `deploy/nginx/certs/privkey.pem`.
4. مقادیر امن در `.env.production` که از `.env.production.example` ساخته می‌شود.
5. Migrationهای EF Core بازبینی‌شده و اعمال‌شده روی دیتابیس.
6. نسخه SQL Server متناسب با مجوز خریداری‌شده؛ `MSSQL_PID` باید `Standard` یا `Enterprise` باشد.

## راه‌اندازی Production
روی سرور Linux یا Windows با Docker:

```bash
cp .env.production.example .env.production
```

مقادیر زیر را با Secretهای تصادفی و مستقل جایگزین کنید:
- `MSSQL_SA_PASSWORD`: رمز مدیریتی SQL Server.
- `MSSQL_APP_USER` و `MSSQL_APP_PASSWORD`: Login اختصاصی برنامه؛ هرگز `sa` نباشد.
- `JWT_SECRET`: حداقل ۳۲ بایت تصادفی.
- `PUBLIC_ORIGIN`: فقط Origin دامنه HTTPS، بدون مسیر.
- `MSSQL_PID`: `Standard` یا `Enterprise` بر اساس مجوز.

دسترسی فایل را در Linux محدود کنید:
```bash
chmod 600 .env.production
```

گواهی کامل و کلید خصوصی را در مسیرهای گفته‌شده قرار دهید. سپس در PowerShell:
```powershell
npm run check:production-env
.\scripts\deploy-production.ps1
```
یا در Linux:
```bash
npm run check:production-env
docker compose -f docker-compose.production.yml --env-file .env.production config --quiet
docker compose -f docker-compose.production.yml --env-file .env.production up -d --build
```

پس از استقرار:
```bash
docker compose -f docker-compose.production.yml --env-file .env.production ps
docker compose -f docker-compose.production.yml --env-file .env.production logs --tail 200 api web db proxy
```

Health checks:
- `https://YOUR-DOMAIN/api/health` — سلامت وب و API.
- API `/health/live` — liveness.
- API `/health/ready` — اتصال پایگاه داده.

فقط Nginx روی پورت‌های 80 و 443 منتشر می‌شود. SQL Server، API و Next.js در شبکه داخلی Docker باقی می‌مانند. فایل‌های نسخه پزشکی در Volume جداگانه نگهداری می‌شوند.

## نکته حیاتی: EF Core Migrations
در این نسخه، Migrationهای EF Core هنوز در مخزن موجود نیستند. برنامه در Production عمداً `EnsureCreatedOnStartup` را رد می‌کند تا ساختار دیتابیس به‌صورت ناخواسته تغییر نکند. اسکریپت preflight تا زمان وجود فایل‌های Migration، اجرای استقرار را متوقف می‌کند.

**بنابراین Production هنوز Go-Live-ready نیست.** ابتدا باید Migration baseline از مدل فعلی تولید و بازبینی شود، روی دیتابیس آزمایشی اعمال و با ساختار دیتابیس فعلی تطبیق داده شود؛ سپس Backup گرفته شود و Migration کنترل‌شده روی Production اجرا شود. مقدار `EnsureCreatedOnStartup=false` باید در Production حفظ شود؛ این گزینه را برای دور زدن این کنترل فعال نکنید.

پس از آماده‌شدن schema، اسکریپت `scripts/provision-app-login.sql` را با `sqlcmd` و رمز اختصاصی اجرا کنید. Login برنامه فقط دسترسی‌های `db_datareader` و `db_datawriter` می‌گیرد و نباید عضو `sysadmin` باشد. دستورات این اسکریپت فقط پس از ایجاد دیتابیس و schema قابل اجرا هستند.

## امنیت و عملیات
- `.env.production` و کلیدهای TLS از Git مستثنا هستند؛ آن‌ها را در Secret Manager یا فایل با دسترسی محدود نگهداری کنید.
- پس از ساخت اولین مدیر، متغیرهای Bootstrap Admin را حذف کنید.
- Nginx از TLS 1.2/1.3 استفاده می‌کند و HTTP را به HTTPS هدایت می‌کند.
- اگر IP یا subnet شبکه داخلی Docker تغییر کند، `ForwardedHeaders:KnownProxies` و IP ثابت Nginx باید هماهنگ تغییر کنند.
- SQL Server backup را خارج از میزبان اصلی نیز به‌صورت رمزگذاری‌شده نگهداری و بازیابی را در محیط جداگانه تمرین کنید.
- لاگ‌ها با سقف 10MB و 5 فایل چرخش دارند؛ این قابلیت جایگزین سامانه مرکزی مانیتورینگ، هشداردهی و tracing نیست.

## محیط توسعه
`docker-compose.yml` و `.env.example` برای توسعه محلی هستند. در این محیط `ASPNETCORE_ENVIRONMENT=Development` و `EnsureCreatedOnStartup=true` قابل استفاده است. این تنظیمات را به Compose Production منتقل نکنید.

## آزمون‌های اجراشده در این فاز
```bash
npm run test:release
npm run test:phase15
npm run test:phase16
```
آزمون‌های ایستا در این محیط موفق شدند. Build واقعی .NET، Docker build/up، اعتبارسنجی Nginx با گواهی واقعی، SQL Server و Migration به دلیل نبود ابزار/گواهی/پایگاه داده در این محیط اجرا نشده‌اند.
