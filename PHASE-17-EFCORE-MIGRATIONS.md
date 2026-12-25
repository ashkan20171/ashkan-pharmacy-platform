# Ashkan Pharmacy — Phase 17: EF Core Migration & Database Release

## هدف فاز
ایجاد مسیر قابل ممیزی برای تبدیل مدل EF Core به Migration، تولید SQL تکرارپذیر (idempotent)، بررسی baseline دیتابیس‌های موجود و اعمال کنترل‌شده تغییرات در Staging/Production.

## وضعیت واقعی مخزن در شروع فاز
- `PharmacyDbContext` در پروژه Infrastructure قرار دارد و از `IdentityDbContext<ApplicationUser>` ارث می‌برد.
- بسته‌های EF Core و SQL Server روی نسخه `10.0.16` هستند.
- در حالت Development، `DatabaseSeeder` می‌تواند `EnsureCreatedAsync()` را اجرا کند؛ Production این گزینه را رد می‌کند.
- هیچ Migration یا ModelSnapshot واقعی در نسخه ورودی وجود نداشت. بنابراین در این فاز Migration ساختگی یا خالی اضافه نشده است.
- سابقه اجرای `EnsureCreated` در دیتابیس‌های محلی/قدیمی قابل استنتاج از سورس نیست و باید برای هر دیتابیس جداگانه بررسی شود.

## ابزارها
یک `PharmacyDbContextFactory` برای ابزار EF اضافه شده تا تولید Migration به اجرای startup API و Secretهای JWT وابسته نباشد. برای طراحی مدل، connection string پیش‌فرض صرفاً placeholder است و به دیتابیس وصل نمی‌شود؛ برای عملیات واقعی فقط از Secret محیطی استفاده کنید.

پیش‌نیاز: .NET 10 SDK، `dotnet-ef` سازگار با EF Core 10، Node.js و در زمان اعمال SQL ابزار `sqlcmd`.

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
# فقط یک بار، برای ساخت migration واقعی از مدل جاری:
.\scripts\create-migration.ps1 -Name InitialCreate
# تولید SQL idempotent برای بازبینی؛ این مرحله دیتابیس را تغییر نمی‌دهد:
.\scripts\generate-migration-script.ps1 -OutputFile ashkan-pharmacy-release.sql
```

Migration تولیدشده و فایل `*ModelSnapshot.cs` را در Git commit کنید. فایل SQL خروجی را DBA/توسعه‌دهنده دوم بازبینی کند و در مخزن انتشار/آرشیو امن نگه دارد.

## مهم: دیتابیس تازه در برابر دیتابیس EnsureCreated

### دیتابیس تازه و خالی
1. دیتابیس را با نام و collation مورد تأیید DBA ایجاد کنید.
2. SQL idempotent تولیدشده را روی دیتابیس تازه Staging اجرا کنید.
3. وجود جداول Identity و دامنه، کلیدهای خارجی، indexها و precision ستون‌های مالی را بررسی کنید.
4. سناریوهای ثبت سفارش، موجودی، مرجوعی، نسخه، حسابداری و ورود کاربر را آزمایش کنید.

### دیتابیس موجود که احتمالاً با EnsureCreated ساخته شده
`EnsureCreated` جدول `__EFMigrationsHistory` را به‌عنوان baseline مهاجرت EF ثبت نمی‌کند. اجرای کورکورانه Migration اولیه روی چنین دیتابیسی می‌تواند به خطای «جدول از قبل وجود دارد» یا اختلاف ساختار منجر شود.

1. ابتدا full backup بگیرید و آن را در محیط جداگانه Restore و صحت آن را اثبات کنید.
2. فایل `backend/database/diagnostics/schema-baseline-check.sql` را فقط برای گزارش اولیه اجرا کنید.
3. دیتابیس را با یک نسخه Restore‌شده بررسی کنید؛ همه ستون‌ها، نوع/طول/nullable، defaultها، indexها، FKها، precision، Identity schema و داده‌ها باید با مدل و Migration تولیدشده تطبیق داده شوند.
4. اگر اختلاف وجود دارد، migration انتقالی اختصاصی و SQL اصلاحی تهیه کنید؛ داده‌ها را حذف یا جدول‌ها را بازسازی نکنید مگر با طرح مصوب و بازیابی آزموده‌شده.
5. تنها پس از تطبیق کامل، DBA باید روش baseline را انتخاب و ثبت کند. ثبت دستی رکورد در `__EFMigrationsHistory` صرفاً پس از اثبات schema equivalence مجاز است؛ این کار را خودکار نکرده‌ایم.

## اعمال SQL بازبینی‌شده
اسکریپت `scripts/apply-reviewed-migration.ps1` به‌صورت پیش‌فرض فقط Preview می‌کند. برای اجرا، فایل SQL بازبینی‌شده، مدرک Backup و متغیرهای محیط امن لازم‌اند:

```powershell
$env:ASHKAN_SQL_SERVER = 'sql-host,1433'
$env:ASHKAN_SQL_DATABASE = 'AshkanPharmacy_Staging'
$env:ASHKAN_SQL_USER = 'migration_operator'
$env:SQLCMDPASSWORD = '<از Secret Manager وارد شود>'
.\scripts\apply-reviewed-migration.ps1 -Environment Staging -SqlFile .\artifacts\database\ashkan-pharmacy-release.sql -BackupEvidence .\evidence\staging-backup-restore.txt
# فقط پس از بازبینی و تأیید صریح:
.\scripts\apply-reviewed-migration.ps1 -Environment Staging -SqlFile .\artifacts\database\ashkan-pharmacy-release.sql -BackupEvidence .\evidence\staging-backup-restore.txt -Execute -Confirm
```

برای Production همین روند باید پس از موفقیت کامل Staging، پنجره نگهداری، تأیید DBA، backup قابل بازیابی و برنامه rollback انجام شود. از حساب migration با حداقل مجوز لازم استفاده کنید؛ حساب runtime برنامه نباید مجوز DDL داشته باشد. Secret را در فایل، Git یا command history قرار ندهید.

## Rollback و بازیابی
- قبل از تغییر schema، full backup و در صورت نیاز log backup تهیه شود.
- rollback خودکار و کورکورانه با `dotnet ef database update <previous>` توصیه نمی‌شود؛ Down ممکن است داده را حذف کند.
- برای هر Release، rollback SQL یا forward-fix جداگانه و بازبینی‌شده آماده شود.
- در رخداد داده‌ای/ساختاری، بازیابی از backup آزموده‌شده طبق RPO/RTO مصوب بر اجرای Down اولویت دارد.
- API را تا تأیید Migration و smoke test روی Staging منتشر نکنید.

## کنترل‌ها
`npm run test:phase17` اعتبارسنجی ساختاری اسکریپت‌ها و این واقعیت را بررسی می‌کند که preflight فقط با Migration واقعی و ModelSnapshot عبور کند. `npm run check:production-env` نیز اکنون همین checker را فراخوانی می‌کند.

## محدودیت این تحویل
در محیط ساخت این بسته، .NET SDK/`dotnet-ef` و SQL Server در دسترس نبودند؛ بنابراین Migration واقعی، Build دات‌نت، SQL generation، Restore و اجرای SQL روی دیتابیس انجام نشده است. Production preflight تا زمان تولید و بازبینی Migration واقعی عمداً fail می‌شود. هیچ ادعایی درباره تطبیق schema دیتابیس موجود وجود ندارد.
