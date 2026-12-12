# Sahamtahlil — فریم‌ورک فارسی راست‌چین (Blazor Server)

این ریپو پایهٔ آمادهٔ پروژه‌هاست: هویت و ورود (OTP + رمز)،
مدیریت کاربران و نقش‌ها، مجوزها، منوی داده‌محور، لاگ رویدادها، اعلان‌ها (کارتابل + وب‌پوش)،
صف پیام (Outbox)، توکن API موبایل، پرداخت، تنظیمات قابل‌ویرایش،
ابزارهای فارسی‌سازی و خروجی/ورودی اکسل و PDF.

## پیش‌نیازها

۱. نصب [.NET 10 SDK](https://dotnet.microsoft.com/download)
۲. نصب SQL Server (یا دسترسی به یک نمونهٔ در دسترس) — رشتهٔ اتصال را بعداً در
   `appsettings.json` می‌گذارید
۳. نصب ابزار EF (فقط برای ساخت مایگریشن‌های بعدی):

```bash
dotnet tool install --global dotnet-ef
```

## گام ۱ — نصب قالب (فقط یک‌بار در هر دستگاه)

```bash
git clone https://github.com/satarniakan/EmptyFrawework.git
cd EmptyFrawework
dotnet new install .
```

برای اطمینان که نصب شده:

```bash
dotnet new list empty-platform
```

باید یک سطر با نام `Sahamtahlil (Persian RTL Blazor)` ببینید.

## گام ۲ — ساخت پروژهٔ جدید

یک پوشهٔ **خالی** بسازید و قالب را داخلش باز کنید (اسم پروژه را به‌جای `MyProject` بگذارید):

```bash
mkdir MyProject
cd MyProject
dotnet new empty-platform -n MyProject
```

> میزبان (`Sahamtahlil.Host`) تنها بخشِ سورسِ خروجی قالب است؛ سه لایهٔ پایه به‌صورت
> بستهٔ NuGet نسخه‌دار مصرف می‌شوند (بخش «مدل بسته‌های نسخه‌دار» را ببینید). اگر
> میزبان خودتان را دارید، پوشهٔ `Sahamtahlil.Host/` را پاک کنید و خطش را از
> `MyProject.slnx` بردارید و میزبان خود را با همان سه نقطهٔ اتصال وصل کنید.

## گام ۳ — تنظیم اتصال دیتابیس

میزبان اجراشونده، پروژهٔ `Sahamtahlil.Host` است — تنها پروژهٔ اجرایی؛ همین را اجرا کنید:

```bash
dotnet run --project Sahamtahlil.Host
```

فایل
`Sahamtahlil.Host/appsettings.json.example` را به `appsettings.json` (کنار خودش)
کپی کنید و مقادیر واقعی (نام دیتابیس و رمز `sa`) را بگذارید. خودِ `appsettings.json`
عمداً در `.gitignore` است و هیچ‌وقت در گیت ثبت نمی‌شود.

## گام ۴ — ساخت و تست

پیش از ساخت، بسته‌های پایه را در فید پروژهٔ خود گذاشته باشید (بخش «مدل بسته‌های
نسخه‌دار» ← «رساندن بسته‌ها به پروژهٔ ساخته‌شده»). سپس:

```bash
dotnet build MyProject.slnx
dotnet test MyProject/MyProject.Tests/MyProject.Tests.csproj
```

هر دو باید سبز شوند. اگر قرمز شدند، همان خطا را بخوانید — معمولاً یا رشتهٔ اتصال
اشتباه است یا ابزار EF نصب نیست.

## گام ۵ — اولین اجرا

مرورگر را روی همان آدرسی که در ترمینال چاپ شد باز کنید
(با `dotnet run --project Sahamtahlil.Host` که در گام ۳ اجرا کردید).

جدول‌های پایه (کاربران، نقش‌ها، OTP، اعلان‌ها، لاگ‌ها، Outbox) با `MigrateAsync`
هنگام startup خودکار ساخته می‌شوند. مرورگر را روی همان آدرسی که در ترمینال چاپ شد
باز کنید. برای اینکه خودتان ادمین شوید، قبلاً `Identity:FirstAdminPhoneNumber` را
روی شمارهٔ خودتان گذاشته باشید؛ آن شماره با اولین ورودِ OTP نقش «ادمین» می‌گیرد
و همهٔ کاربران تازه نقش «کاربر» می‌گیرند.

## گام ۶ — نسخهٔ خودتان را در گیت ثبت کنید

```bash
git init -b master
git add -A
git commit -m "Start from empty-platform template"
```

بعد اگر ریپوی خالی در گیت‌هاب ساختید، وصلش کنید و push بزنید:

```bash
git remote add origin https://github.com/<user>/<repo>.git
git push -u origin master
```

## گام‌های بعدی (دامنهٔ خودتان)

**راهنمای تصویری قدم‌به‌قدم:** فایل `docs/guide.html` را در مرورگر باز کنید —
از ساخت پروژه تا نوشتن اولین کد بیزینس، با مثال ماژول سفارش‌ها.
**اسکیمای دیتابیس برای ریستور:** `docs/database.sql` (تولیدشده از مایگریشن‌ها).

از این‌جا به بعد فقط سه نقطهٔ اتصال را پیاده کنید — **پایه را ویرایش نکنید**:

| # | چه چیزی بدهید | کجا |
|---|---|---|
| ۱ | فهرست مجوزهای سامانه | `IPermissionCatalog` |
| ۲ | ساختار منو | `INavProvider` |
| ۳ | مدل EF دامنه + ریپازیتوری‌ها | `ISahamtahlilModule` برای مدل + اینترفیس `IDomainUnitOfWork : ISahamtahlilUnitOfWork` و کلاس مشتق از `SahamtahlilUnitOfWork` (سازنده‌اش فقط context و provider می‌گیرد تا با به‌روزرسانی پایه نشکند) |

الگوی هر سه — یک `IPermissionCatalog` با چند کلید، یک `INavProvider` با چند گروه،
و یک کلاس `ISahamtahlilModule` با `ConfigureModel` — در `Sahamtahlil.Host/AppSetup.cs`
به‌صورت خالی آماده است. وقتی مدل دامنه را اضافه کردید، مایگریشن تازه بسازید:

```bash
dotnet ef migrations add <Name> --project Sahamtahlil.Host --startup-project Sahamtahlil.Host
```

## مسیرهای اصلی میزبان نمونه

| مسیر | چه کاری؟ | دسترسی |
|---|---|---|
| `/` | خانه | همهٔ کاربران واردشده |
| `/notifications` | آرشیو اعلان‌ها + فعال‌سازی وب‌پوش | همهٔ کاربران واردشده |
| `/sessions` | نشست‌های فعال (توکن‌ها) و ورودهای اخیر | همهٔ کاربران واردشده |
| `/profile` | پروفایل و تعیین رمز | همهٔ کاربران واردشده |
| `/admin/users` | مدیریت افراد: درج، ویرایش، حذف و نقش‌ها | ادمین |
| `/admin/settings` | تنظیمات سامانه و قالب پیام‌ها | ادمین |
| `/payment-result` | نتیجهٔ برگشت از درگاه | همگانی |

ارسال پیام: هر رویداد دامنه می‌تواند هم‌زمان به کارتابل اعلان‌ها + صف ایمیل/پیامک/پوش
(Outbox؛ ارسال واقعی با `OutboxProcessor` بر اساس `Email:Smtp:*` و `Sms:Provider`) برود.

همهٔ مایگریشن‌ها در پوشهٔ `Sahamtahlil.Host/Migrations` خودِ میزبان‌اند، نه در پایه؛
پس اسکیمای دامنهٔ شما هرگز وارد فریم‌ورک مشترک نمی‌شود. برای مایگریشن‌های بعدیِ ماژول‌ها
حتماً با پروژهٔ میزبان بزنید تا ماژول‌ها وارد مدل شوند:

```bash
dotnet ef migrations add <Name> --project Sahamtahlil.Host --startup-project Sahamtahlil.Host
```

## مدل بسته‌های نسخه‌دار (پایه = بسته، میزبان = سورس)

سه لایهٔ پایه به‌صورت بستهٔ NuGet نسخه‌دار مصرف می‌شوند و فقط میزبان سورس است:

| لایه | در خروجی قالب | چگونه می‌آید |
|---|---|---|
| `Sahamtahlil.Domain` | سورس ندارد | بستهٔ NuGet |
| `Sahamtahlil.Application` | سورس ندارد | بستهٔ NuGet |
| `Sahamtahlil.Infrastructure` | سورس ندارد | بستهٔ NuGet |
| میزبان شما | سورس کامل | تنها چیزی که ویرایش می‌کنید |

نسخهٔ هر سه بسته یکسان است و از کلید `SahamtahlilVersion` در `Directory.Build.props`
می‌آید. خودِ ریپوی فریم‌ورک برای توسعه و تست، پایه را با `ProjectReference` می‌سازد
(`UseSahamtahlilPackages=false`)؛ اما خروجی قالب با `UseSahamtahlilPackages=true` پایه را
از بسته می‌گیرد. فید محلی بسته‌ها در `nuget.config` آدرس‌دهی شده است:
`artifacts/packages/`.

### ساخت یا به‌روزرسانی بسته‌های پایه (در ریپوی فریم‌ورک)

هر وقت پایه را تغییر دادید:

۱. در `Directory.Build.props` مقدار `SahamtahlilVersion` را بالا ببرید (مثلاً `1.0.1`)
۲. بسته‌ها را بسازید:

```bash
dotnet pack Sahamtahlil.Domain/Sahamtahlil.Domain.csproj -c Release -o artifacts/packages
dotnet pack Sahamtahlil.Application/Sahamtahlil.Application.csproj -c Release -o artifacts/packages
dotnet pack Sahamtahlil.Infrastructure/Sahamtahlil.Infrastructure.csproj -c Release -o artifacts/packages
```

۳. تست بگیرید تا مطمئن شوید پایه سالم است:

```bash
dotnet build Sahamtahlil.slnx
dotnet test Sahamtahlil.Tests/Sahamtahlil.Tests.csproj
```

### رساندن بسته‌ها به پروژهٔ ساخته‌شده

خروجی قالب یک `nuget.config` دارد که فید محلی `artifacts/packages` را نشانه می‌گیرد.
سه بستهٔ `.nupkg` را داخل همان پوشه در پروژهٔ خود کپی کنید و `dotnet restore` بگیرید.
برای ارتقای پایه در پروژهٔ موجود، بستهٔ نسخهٔ جدید را در همان پوشه بگذارید و
`SahamtahlilVersion` را در `Directory.Build.props` پروژهٔ خود بالا ببرید.

## به‌روزرسانی قالب در آینده

وقتی این ریپو به‌روز شد، روی دستگاه خودتان:

```bash
cd EmptyFrawework
git pull
dotnet new install .
```

توجه: پروژه‌هایی که قبلاً ساخته‌اید خودکار به‌روز **نمی‌شوند** (خروجی قالب snapshot
است). برای انتقال اصلاحات پایه به پروژهٔ موجود، نسخهٔ `SahamtahlilVersion` را بالا
ببرید، بسته‌ها را دوباره pack بگیرید (بخش بالا) و بستهٔ جدید را به فید پروژه برسانید.

## ساختار

| مسیر | نقش |
|---|---|
| `Sahamtahlil.Domain` | هویت (`ApplicationUser`)، مجوز (`Permissions` فقط `ClaimType` دارد)، نقش‌های پایه + `IPermissionCatalog`، قراردادهای زیرساخت (`IFileStorage`، `ISmsSender`، `IEmailSender`، `IPaymentGateway`، `ICaptchaValidator`)، انتیتی‌های پایه (AuditLog، OtpCode، OtpThrottle، OutboxMessage، Notification، Setting، Payment، ApiToken، LoginHistory، PushSubscription)، `ISahamtahlilUnitOfWork`، جست‌وجوی فارسی (`PersianSearch`) |
| `Sahamtahlil.Application` | سرویس‌های پایه (Auth، Otp، Audit، Permission، UserAdmin، Notification، Outbox، ApiToken، LoginHistory، Setting، NumberSeries، Payment، Push، Impersonation) + Helpers فارسی + Exports اکسل/PDF + ایمپورت اکسل + ترجمهٔ یکتای خطا (`ExceptionTranslator`) + کارهای تکرارشونده (`IRecurringJob`) |
| `Sahamtahlil.Infrastructure` | `SahamtahlilDbContext` (ماژولار با `ISahamtahlilModule`) + `SahamtahlilUnitOfWork` (تراکنش واقعی)، `RoleSeeder`، فرستنده‌های پیامک/ایمیل، درگاه زرین‌پال، Turnstile، وب‌پوش VAPID — بدون هیچ مایگریشن (مال میزبان است) |
| `Sahamtahlil.Host` | **تنها پروژهٔ اجرایی و تنها پروژهٔ وب (startup)** — همهٔ لایهٔ وب اینجاست: صفحات ورود/OTP/پروفایل/خانه/نشست‌ها/ادمین/تنظیمات/نتیجهٔ پرداخت، `MainLayout` (بنر جانشینی)، `NavMenu` داده‌محور (`INavProvider`)، `Routes`، کامپوننت‌های `Shared/App*` + دکمهٔ وب‌پوش + زیرساخت اجرا (`SahamtahlilSetup`، endpointها، سرویس‌های پس‌زمینه)؛ مایگریشن‌ها (`Migrations/`) و فکتوری design-time هم اینجاست |

## خطاهای پرتکرار

| علامت | علت و راه‌حل |
|---|---|
| `dotnet new list` قالب را نشان نمی‌دهد | `dotnet new install .` را از داخل پوشهٔ `EmptyFrawework` اجرا کنید |
| خروجی قالب پوشهٔ تودرتو ساخت (`MyProject/MyProject`) | طبیعی است (`preferNameDirectory`)؛ داخل پوشهٔ داخلی کار کنید |
| خطای اتصال SQL هنگام `run` | رشتهٔ اتصال در `appsettings.json` را چک کنید و مطمئن شوید SQL Server بالاست |
| `dotnet-ef` شناخته نمی‌شود | گام پیش‌نیازها (نصب global) را انجام دهید |
| خطای «رکورد ساختار پیکربندی» یا رشتهٔ اتصالِ خالی هنگام `run` | `Sahamtahlil.Host/appsettings.json` ساخته نشده؛ از `appsettings.json.example` کپی کنید |
| میزبان نمونه را نمی‌خواهم | پوشهٔ `Sahamtahlil.Host/` را پاک کنید و خطش را از `*.slnx` بردارید و میزبان خودتان را با همان سه نقطهٔ اتصال وصل کنید |
| وابستگی‌های NuGet گزارش `NU1510`/`NU1605` می‌دهند | نسخه‌ها را فقط از `Directory.Packages.props` عوض کنید و یک‌بار `dotnet restore` بگیرید |

## نگه‌داری نسخه‌ها (به‌روزرسانی وابستگی‌ها)

وابستگی‌های این ریپو سه جنس‌اند و هر کدام روش به‌روزرسانی خودش را دارد.
قاعدهٔ کلی: اول در همین ریپو به‌روز کن و تست بگیر، بعد قالب را دوباره نصب کن تا
پروژه‌های تازه از نسخهٔ جدید ساخته شوند.

### ۱. بسته‌های NuGet (ساده‌ترین)

```bash
# دیدن همهٔ نسخه‌های جدید در کل حل
dotnet list Sahamtahlil.slnx package --outdated

# به‌روزرسانی یک بسته در همهٔ پروژه‌ها
dotnet add Sahamtahlil.Infrastructure/Sahamtahlil.Infrastructure.csproj \
    package Microsoft.EntityFrameworkCore.SqlServer

# به‌روزرسانی همه‌چیز به آخرین نسخهٔ پایدار (با احتیاط، یکی‌یکی تست کنید)
dotnet outdated --upgrade  # نیاز به ابزار: dotnet tool install -g dotnet-outdated-tool
```

بعد از هر به‌روزرسانی:

```bash
dotnet build Sahamtahlil.slnx
dotnet test Sahamtahlil.Tests/Sahamtahlil.Tests.csproj
```

نکتهٔ مهم: نسخهٔ همهٔ بسته‌های NuGet از یک جا، یعنی `Directory.Packages.props`
خوانده می‌شود (مدیریت متمرکز نسخه). پس بسته‌های `Microsoft.EntityFrameworkCore*`،
Identity و `Microsoft.Extensions.*` **همه با هم و هم‌نسخه** به‌روز می‌شوند؛ وگرنه
خطای ناسازگاری runtime می‌گیرید. ابزار `dotnet-ef` را هم هم‌نسخه نگه دارید:

```bash
dotnet tool update --global dotnet-ef
```

### ۲. خودِ ‎.NET SDK

نسخهٔ فعلی: `net10.0` (در همهٔ `*.csproj`ها، کلید `TargetFramework`).

برای ارتقا به نسخهٔ اصلی بعدی (مثلاً ۱۱):

۱. جدیدترین SDK را از [dotnet.microsoft.com](https://dotnet.microsoft.com/download) نصب کنید
۲. در همهٔ `*.csproj`ها `net10.0` را عوض کنید:

```bash
# ویندوز (PowerShell) — از ریشهٔ ریپو اجرا شود
Get-ChildItem -Recurse -Filter *.csproj |
    ForEach-Object {
        $t = [IO.File]::ReadAllText($_.FullName)
        [IO.File]::WriteAllText($_.FullName, $t.Replace('net10.0', 'net11.0'))
    }
```

۳. بسته‌های NuGet را هم به نسخه‌های سازگار با SDK جدید ببرید (بخش ۱)
۴. `dotnet build` و `dotnet test` بگیرید و migration تازه بسازید تا snapshot مدل با
   نسخهٔ جدید EF هم‌خوان شود

برای **قفل‌کردن نسخهٔ SDK** در تیم (که همه با همان SDK بسازند)، این ریپو از قبل
فایل `global.json` دارد:

```json
{
  "sdk": {
    "version": "10.0.100",
    "rollForward": "latestFeature"
  }
}
```

`rollForward: latestFeature` یعنی وصله‌های امنیتی خودکار می‌آیند ولی نسخهٔ اصلی عوض
نمی‌شود.

### ۳. Bootstrap و فایل‌های `wwwroot/lib` (حساس‌ترین)

نسخهٔ فعلی Bootstrap: **۵.۳.۳** (داخل `wwwroot/lib/bootstrap` به‌صورت vendored کپی
شده). فایل `Sahamtahlil.Host/libman.json` دقیقاً مشخص می‌کند هر کتابخانه از کجا آمده
و کدام فایل‌ها کپی شده‌اند — قبل از هر به‌روزرسانی اول آن را بخوانید.

دو راه برای به‌روزرسانی هست — راه اول (LibMan) تمیزتر است:

**راه اول — با LibMan (پیشنهاد):**

۱. در `libman.json` شمارهٔ نسخه را عوض کنید (مثلاً `bootstrap@5.3.3` به `bootstrap@5.3.8`)
۲. restore کنید تا فایل‌ها دوباره دانلود شوند:

```bash
cd Sahamtahlil.Host
dotnet tool install -g Microsoft.Web.LibraryManager.Cli
libman restore
```

۳. اگر پوشهٔ `lib` فایل‌های اضافی دستی هم دارد (مثل `bootstrap.bundle.min.js` که در
   فهرست libman نیست)، آن‌ها را دستی از بستهٔ دانلودشده کپی کنید
۴. نسخهٔ جدید را در جدول «نسخه‌های فعلی» پایین همین بخش ثبت کنید
۵. سایت را با چشم بازبینی کنید: منوی راست‌چین، مودال‌ها، فرم‌ها و حالت موبایل —
   تست خودکار برای CSS نداریم و regression بصری فقط با چشم گرفته می‌شود
   (فایل‌های `*.rtl.css` برای راست‌چین حیاتی‌اند)

**راه دوم — دستی:**

۱. نسخهٔ جدید را از [getbootstrap.com](https://getbootstrap.com) دانلود کنید
   (فایل `bootstrap-5.x.x-dist.zip`) و جایگزین پوشهٔ `wwwroot/lib/bootstrap` کنید
۲. `libman.json` را هم به همان نسخه به‌روز کنید تا سند و واقعیت یکی بمانند

قانون: **Bootstrap را هیچ‌وقت هم‌زمان با ارتقای ‎.NET به‌روز نکنید.** یکی را ببرید
بالا، تست بگیرید، کامیت کنید، بعد سراغ دومی بروید تا اگر چیزی شکست بدانید مقصر کدام است.

### ۴. نسخه‌های فعلی (هنگام به‌روزرسانی این جدول را هم عوض کنید)

| وابستگی | نسخهٔ فعلی | کجا ثبت شده |
|---|---|---|
| .NET / TargetFramework | `net10.0` | `Directory.Build.props` |
| همهٔ نسخه‌های NuGet | — | `Directory.Packages.props` (مدیریت متمرکز نسخه) |
| EF Core / Identity / Extensions | ۱۰.۰.۱۲ | `Directory.Packages.props` + `dotnet-ef` |
| Bootstrap | ۵.۳.۳ | `Sahamtahlil.Host/wwwroot/lib/bootstrap` |
| bootstrap-icons | ۱.۱۱.۳ | `Sahamtahlil.Host/wwwroot/lib/bootstrap-icons` |
| QuestPDF | ۲۰۲۶.۹.۱ | `Directory.Packages.props` |
| ClosedXML | ۰.۱۰۴.۲ | `Directory.Packages.props` |
| WebPush | ۱.۰.۱۳ | `Directory.Packages.props` |
| xunit | ۲.۹.۳ | `Directory.Packages.props` |

### ۵. خودکارسازی

این ریپو از قبل دو فایل برای این کار دارد:

- `.github/workflows/ci.yml` — روی هر push/PR یک `dotnet restore`، `dotnet build`
  و `dotnet test` می‌گیرد. کافی است ریپو را به گیت‌هاب بدهید.
- `.github/dependabot.yml` — هر هفته PR خودکار برای نسخه‌های جدید NuGet و
  اکشن‌ها می‌آورد؛ شما فقط build/test بگیرید و merge کنید. برای Bootstrap چون
  دستی وارد می‌شود، Dependabot فقط خبر می‌دهد و جایگزینی همچنان دستی است.

```yaml
version: 2
updates:
  - package-ecosystem: "nuget"
    directory: "/"
    schedule:
      interval: "weekly"
    open-pull-requests-limit: 5
```

## اجرای سریع با داکر (بدون نصب SQL Server)

```bash
docker compose up --build
```

مرورگر: `http://localhost:8080`. رمز dev دیتابیس و بقیه مقادیر داخل `docker-compose.yml`
هست؛ `Identity:FirstAdminPhoneNumber` را همان‌جا با شمارهٔ خودتان پر کنید تا با اولین
ورود ادمین شوید.

### استقرار production

```bash
cp .env.example .env   # و مقادیر واقعی را بگذارید (.env در گیت نمی‌رود)
docker compose -f docker-compose.yml -f docker-compose.prod.yml up --build -d
```

تفاوت‌ها با حالت توسعه: محیط `Production`، رمز `sa` از `.env` (نه داخل فایل)،
پورت SQL به بیرون بسته و ری‌استارت خودکار.
بکاپ دیتابیس را با Agent/تسک زمان‌بندی سرور بگیرید؛ برای ریستور، `docs/database.sql`
و دستورهای اول همان فایل را ببینید.

## قابلیت‌های پایه (راهنمای تنظیمات)

همه از `appsettings.json` (الگو: `appsettings.json.example`) تنظیم می‌شوند —
ولی مقدار مؤثر هر کلید عملیاتی از صفحهٔ **مدیریت ← تنظیمات** (`/admin/settings`) هم
قابل تغییر است، با ترتیب: **ردیف دیتابیس ← appsettings ← پیش‌فرض**.
کلیدهای API و رمزها در دیتابیس **رمزنگاری‌شده** ذخیره و هرگز نمایش داده نمی‌شوند.
انتخابِ درگاه (`Fake`/`Kavenegar`/`ZarinPal`/…) در `appsettings` می‌ماند.

| بخش | کلیدها | توضیح |
|---|---|---|
| `Sms` | `Provider`: `Fake`/`Kavenegar` | پیامک نمایشی (لاگ) یا واقعی |
| `Email:Smtp` | `Host`، `Port`، … | `Host` خالی یعنی ارسال با خطا در Outbox ثبت می‌شود |
| `Payment` | `Provider`: `Fake`/`ZarinPal` | شروع: `POST /api/v1/payments`؛ برگشت: `/payments/callback` |
| `Captcha` | `Provider`: `Turnstile`/`Fake`/خالی | کپچای مسیر درخواست OTP؛ ویجت لاگین خودکار می‌آید |
| `Push:Vapid` | `Subject`، `PublicKey`، `PrivateKey` | وب‌پوش؛ ساخت کلید: `npx web-push generate-vapid-keys` |
| `ApiTokens` | `LifetimeDays` (پیش‌فرض ۱۸۰) | عمر توکن موبایل؛ ورود موبایل با OTP (`POST /api/v1/auth/otp/verify`) یا با رمز (`POST /api/v1/auth/login` — مسیر جایگزین وقتی پیامک قطع است) |
| `Support` | `ImpersonationEnabled` | جانشینی ادمین (پیش‌فرض خاموش) |
| `Storage` | `RootPath`، `MaxFileSizeBytes`، `AllowedExtensions` | فایل‌استوریج محلی |

نقاط توسعهٔ دامنه (بدون ویرایش پایه): `IPermissionCatalog` (مجوز ← policy خودکار)،
`INavProvider` (منو)، `ISettingCatalog` (تنظیمات قابل‌ویرایش)، `ISahamtahlilModule`
(جدول‌های EF)، `IDomainUnitOfWork : ISahamtahlilUnitOfWork` (ریپوهای دامنه با همان تراکنش)،
`IRecurringJob` (کار دوره‌ای)، `INumberSeries` (شمارهٔ سند)،
`ExcelImporter` (ایمپورت با خطای سطری)، `IPaymentGateway` (درگاه جدید).

مستندات خودکار API موبایل فقط در Development است: `/openapi/v1.json`.

## قراردادها

- همهٔ متون فارسی، سمت راست‌به‌چپ؛ تاریخ شمسی و اعداد فارسی در UI.
- لاگ با Serilog (کنسول + فایل روزانه، نگهداری ۱۴ روز).
- محدودیت نرخ روی endpointهای auth (`login`، `otp-request`، `otp-verify`، `profile`).
- endpointهای کوکیِ POST (ورود، OTP، خروج، جانشینی) antiforgery را اعتبارسنجی می‌کنند؛ endpointهای توکن موبایل نه (توکن هدر، کوکی نیست).
- صفحه‌ها تک‌فرم نگه داشته شوند تا DbContext اسکوپ‌دار مدارها به هم نریزد.