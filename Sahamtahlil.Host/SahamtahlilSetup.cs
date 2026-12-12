using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Sahamtahlil.Application;
using Sahamtahlil.Infrastructure;
using Sahamtahlil.Infrastructure.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Sahamtahlil.Application.Jobs;
using Sahamtahlil.Host.Authentication;
using Sahamtahlil.Host.Authorization;
using Sahamtahlil.Host.Endpoints;
using Sahamtahlil.Host.Services;

namespace Sahamtahlil.Host;

/// <summary>
/// متدهای راه‌اندازی مشترک برای هر برنامه‌ای که روی Sahamtahlil می‌نشیند.
/// هر کدام فقط به پایه اشاره دارند؛ هیچ تنظیم دامنه‌ای اینجا نیست.
/// ترتیب فراخوانی در <c>Program.cs</c> مهم است و در README مستند شده.
/// </summary>
public static class SahamtahlilSetup
{
    /// <summary>
    /// ثبت سرویس‌ها: Application + Infrastructure + پیام‌رسانی + OTP + Outbox.
    /// </summary>
    public static IServiceCollection AddSahamtahlil(this IServiceCollection services,
        IConfiguration configuration, bool isDevelopment, string? migrationsAssembly = null)
    {
        services.AddSahamtahlilApplication();
        services.AddSahamtahlilInfrastructure(configuration, isDevelopment, migrationsAssembly);

        // cache توزیع‌شده: اگر اتصال Redis تنظیم شده باشد از Redis استفاده می‌شود،
        // در غیر این صورت InMemory (برای توسعه و محیط‌های تک‌نشانه‌ای).
        var redisConfig = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConfig))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConfig;
                options.InstanceName = "Sahamtahlil:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        // Output Cache برای صفحات/endpointهای خواندنی (کاهش بار پایگاه‌داده)
        services.AddOutputCache(options =>
        {
            options.DefaultExpirationTimeSpan = TimeSpan.FromMinutes(5);
            options.AddBasePolicy(builder => builder.Expire(TimeSpan.FromSeconds(60)));
            options.AddPolicy("public", builder => builder.Expire(TimeSpan.FromMinutes(10)));
            options.AddPolicy("private-5m", builder => builder.Expire(TimeSpan.FromMinutes(5)));
        });

        services.AddCascadingAuthenticationState();

        // fetchهای JS توکن ضدجعل را در هدر X-XSRF-TOKEN می‌فرستند (platformApi.post)؛
        // فرم‌ها همان فیلد مخفی پیش‌فرض. اینجا ثبت می‌شود (نه Program) تا هر میزبانی
        // که MapSahamtahlil را صدا می‌زند — از جمله هاست تست — سرویس را داشته باشد.
        services.AddAntiforgery(options => options.HeaderName = "X-XSRF-TOKEN");

        // پایه خودش سرویس‌های مجوزدهی را ثبت می‌کند تا به «تصادفی» بودنِ
        // AddRazorComponents در میزبان وابسته نباشد (وگرنه هر میزبانی که
        // Razor Components اضافه نکند، هنگام UseAuthorization خطا می‌گیرد).
        services.AddAuthentication(options =>
        {
            options.DefaultForbidScheme = ApiTokenAuthenticationHandler.SchemeName;
        })
            .AddScheme<AuthenticationSchemeOptions, ApiTokenAuthenticationHandler>(
                ApiTokenAuthenticationHandler.SchemeName, displayName: "API Token", configureOptions: _ => { });

        services.AddAuthorizationBuilder()
            // endpointهای API موبایل: فقط توکن، نه کوکی
            .AddPolicy("Api", policy => policy
                .AddAuthenticationSchemes(ApiTokenAuthenticationHandler.SchemeName)
                .RequireAuthenticatedUser())
            // endpointهای مشترک وب و موبایل (اعلان‌ها، شروع پرداخت): کوکی یا توکن
            .AddPolicy("App", policy => policy
                .AddAuthenticationSchemes(
                    IdentityConstants.ApplicationScheme,
                    ApiTokenAuthenticationHandler.SchemeName)
                .RequireAuthenticatedUser());

        // سیاست‌ساز خودکار: هر کلید IPermissionCatalog خودش یک policy است.
        // باید بعد از AddAuthorization بیاید تا جایگزین provider پیش‌فرض شود.
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();

        services.AddScoped<ToastService>();
        services.AddSingleton<RecurringJobStatusTracker>();
        services.AddHostedService<OutboxProcessor>();
        services.AddHostedService<RecurringJobRunner>();
        services.AddSingleton<IRecurringJob, OtpCleanupJob>();
        services.AddSingleton<IRecurringJob, DataRetentionJob>();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // درخواست‌های کد پیامکی: حداکثر ۳ در هر ۵ دقیقه از هر IP.
            // (سقف دقیق‌ترِ «به‌ازای هر شماره» در خود OtpService است، چون HTTP فقط IP را می‌بیند.)
            options.AddPolicy("otp-request", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 3,
                        Window = TimeSpan.FromMinutes(5),
                        QueueLimit = 0
                    }));

            // حدس کد: حداکثر ۸ تلاش در هر ۵ دقیقه.
            options.AddPolicy("otp-verify", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 8,
                        Window = TimeSpan.FromMinutes(5),
                        QueueLimit = 0
                    }));

            // ورود با رمز: حداکثر ۱۰ تلاش در هر ۱۵ دقیقه برای جلوگیری از حدس زدن رمز.
            options.AddPolicy("login", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0
                    }));

            // تکمیل پروفایل/گذاشتن رمز — عملیات گرانِ bcrypt است و قبلاً هیچ محدودیتی نداشت،
            // پس یک اسکریپت می‌توانست با درخواست‌های مکرر، CPU سرور را بسوزاند.
            options.AddPolicy("profile", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(10),
                        QueueLimit = 0
                    }));

            // شروع پرداخت: هر درخواست یک فراخوانی واقعی به درگاه + یک ردیف دیتابیس است،
            // پس کاربر لاگین‌کرده هم نباید بتواند با حلقه درگاه را بمباران کند.
            options.AddPolicy("payment-start", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(15),
                        QueueLimit = 0
                    }));
        });

        return services;
    }

    /// <summary>
    /// مسیریابی پیش‌فرض پایه: احراز هویت + اعلان‌ها. مسیریابی دامنه بعد از این می‌آید.
    /// </summary>
    public static IEndpointRouteBuilder MapSahamtahlil(this IEndpointRouteBuilder app)
    {
        app.MapAccountEndpoints();
        app.MapNotificationsEndpoints();
        app.MapNotificationsApiEndpoints();
        app.MapAuthApiEndpoints();
        app.MapPaymentEndpoints();
        app.MapPushEndpoints();
        app.MapImpersonationEndpoints();
        app.MapFileEndpoints();
        app.MapAdminJobsEndpoints();
        return app;
    }

    /// <summary>
    /// تنظیمات پایه که باید در <c>Program.cs</c> میزبان اعمال شود، به‌ترتیب:
    /// هدرهای forwarded، فرهنگ فارسی، مدیریت خطا، middlewareهای امنیتی.
    /// </summary>
    public static RequestLocalizationOptions PersianLocalization() => new()
    {
        DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture("fa-IR"),
        SupportedCultures = [new CultureInfo("fa-IR")],
        SupportedUICultures = [new CultureInfo("fa-IR")]
    };
}