using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public sealed class FinancialsModule : ISahamtahlilModule
{
    public string Name => "Financials";

    public void ConfigureModel(ModelBuilder builder)
    {
        builder.Entity<Company>(e =>
        {
            e.ToTable("Companies");
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Symbol).HasMaxLength(100).IsRequired();
            e.Property(x => x.Industry).HasMaxLength(150);
            e.HasIndex(x => x.Symbol);
            e.HasIndex(x => x.Name);
        });

        builder.Entity<PeriodReport>(e =>
        {
            e.ToTable("PeriodReports");
            e.Property(x => x.AttachmentStorageId).HasMaxLength(100);
            e.Property(x => x.AttachmentOwnerId).HasMaxLength(450);
            e.Property(x => x.AttachmentFileName).HasMaxLength(260);
            e.Property(x => x.Note).HasMaxLength(1000);
            e.HasIndex(x => new { x.CompanyId, x.PeriodYear, x.PeriodMonth });
            e.HasIndex(x => new { x.CompanyId, x.PeriodType, x.PeriodYear, x.PeriodMonth });
            e.HasOne(x => x.Company)
                .WithMany(c => c.Reports)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });


        builder.Entity<PeriodActivity>(e =>
        {
            e.ToTable("PeriodActivities");
            e.Property(x => x.SourceUrl).HasMaxLength(500);
            e.Property(x => x.Note).HasMaxLength(1000);
            // رکوردهای حذف‌شدهٔ نرم نباید ماه را اشغال کنند؛ وگرنه دوباره قابل ثبت نیست
            e.HasIndex(x => new { x.CompanyId, x.PeriodYear, x.PeriodMonth }).IsUnique().HasFilter("[IsDeleted] = 0");
            e.HasOne(x => x.Company)
                .WithMany(c => c.Activities)
                .HasForeignKey(x => x.CompanyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ActivityLine>(e =>
        {
            e.ToTable("ActivityLines");
            e.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Section).HasMaxLength(100);
            e.Property(x => x.Unit).HasMaxLength(50);
            e.Property(x => x.ProductionQty).HasPrecision(18, 3);
            e.Property(x => x.SalesQty).HasPrecision(18, 3);
            e.Property(x => x.SalesPrice).HasPrecision(18, 2);
            e.Property(x => x.SalesAmount).HasPrecision(18, 2);
            e.HasIndex(x => x.PeriodActivityId);
            e.HasOne(x => x.PeriodActivity)
                .WithMany(a => a.Lines)
                .HasForeignKey(x => x.PeriodActivityId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PeriodFigure>(e =>
        {
            e.ToTable("PeriodFigures");
            e.Property(x => x.Value).HasPrecision(18, 2);
            e.HasIndex(x => new { x.PeriodReportId, x.IsConsolidated });
            e.HasOne(x => x.PeriodReport)
                .WithMany(r => r.Figures)
                .HasForeignKey(x => x.PeriodReportId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<BopYear>(e =>
        {
            e.ToTable("BopYears");
            // اعشار مبدأ (مثلاً خدمات) تا ۶ رقم نگه داشته می‌شود تا داده با فایل مرجع یکی بماند
            e.Property(x => x.GoodsExports).HasPrecision(18, 6);
            e.Property(x => x.GoodsImports).HasPrecision(18, 6);
            e.Property(x => x.ServicesExports).HasPrecision(18, 6);
            e.Property(x => x.ServicesImports).HasPrecision(18, 6);
            e.Property(x => x.OilGasExports).HasPrecision(18, 6);
            e.Property(x => x.NonOilExports).HasPrecision(18, 6);
            e.Property(x => x.NetCapitalInflow).HasPrecision(18, 6);
            // رکوردهای حذف‌شدهٔ نرم نباید سال را اشغال کنند؛ وگرنه دوباره قابل ثبت نیست
            e.HasIndex(x => x.Year).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<InflationYear>(e =>
        {
            e.ToTable("InflationYears");
            // نقدینگی تا ۴ رقم اعشار (مطابق دادهٔ فایل مرجع) و رشد تا ۹ رقم نگه داشته می‌شود
            e.Property(x => x.Liquidity).HasPrecision(18, 4);
            e.Property(x => x.RealGdp).HasPrecision(18, 2);
            e.Property(x => x.RealGdpGrowth).HasPrecision(18, 9);
            e.Property(x => x.MarketFx).HasPrecision(18, 2);
            e.Property(x => x.Money).HasPrecision(18, 4);
            e.Property(x => x.QuasiMoney).HasPrecision(18, 4);
            e.Property(x => x.BaseMoney).HasPrecision(18, 4);
            // رکوردهای حذف‌شدهٔ نرم نباید سال را اشغال کنند؛ وگرنه دوباره قابل ثبت نیست
            e.HasIndex(x => x.Year).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<LiquidityMonth>(e =>
        {
            e.ToTable("LiquidityMonths");
            e.Property(x => x.Money).HasPrecision(18, 4);
            e.Property(x => x.QuasiMoney).HasPrecision(18, 4);
            e.Property(x => x.Liquidity).HasPrecision(18, 4);
            e.Property(x => x.MarketFx).HasPrecision(18, 2);
            // رکوردهای حذف‌شدهٔ نرم نباید ماه را اشغال کنند
            e.HasIndex(x => new { x.Year, x.Month }).IsUnique().HasFilter("[IsDeleted] = 0");
        });

        builder.Entity<ShamekhReport>(e =>
        {
            e.ToTable("ShamekhReports");
            e.Property(x => x.HeadlineAdjusted).HasPrecision(5, 2);
            e.Property(x => x.HeadlineUnadjusted).HasPrecision(5, 2);
            e.Property(x => x.IndustryAdjusted).HasPrecision(5, 2);
            e.Property(x => x.IndustryUnadjusted).HasPrecision(5, 2);
            e.Property(x => x.SourceUrl).HasMaxLength(500);
            e.Property(x => x.Note).HasMaxLength(1000);
            // رکوردهای حذف‌شدهٔ نرم نباید ماه را اشغال کنند؛ وگرنه دوباره قابل ثبت نیست
            e.HasIndex(x => new { x.PeriodYear, x.PeriodMonth }).IsUnique().HasFilter("[IsDeleted] = 0");
        });
    }
}
