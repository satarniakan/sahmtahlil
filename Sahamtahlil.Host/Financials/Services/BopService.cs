using System.Globalization;
using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

/// <summary>مدل فرم ثبت/ویرایش یک سال تراز پرداخت. مقادیر عددی الزامی‌اند.</summary>
public class BopYearFormModel
{
    public int Id { get; set; }
    public int Year { get; set; }
    public decimal? GoodsExports { get; set; }
    public decimal? GoodsImports { get; set; }
    public decimal? ServicesExports { get; set; }
    public decimal? ServicesImports { get; set; }
    public decimal? OilGasExports { get; set; }
    public decimal? NonOilExports { get; set; }
    public decimal? NetCapitalInflow { get; set; }
}

/// <summary>
/// تراز پرداخت کشور: نگهداری داده‌های سالانه و ساخت نماهای مشتق‌شده برای نمودارها.
/// </summary>
public sealed class BopService
{
    private readonly IFinancialsUnitOfWork _uow;

    public BopService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<List<BopYearView>> GetAllAsync()
    {
        var rows = await _uow.BopYears.GetAllAsync();
        return rows.Select(r => new BopYearView(r)).ToList();
    }

    public async Task<BopYearFormModel?> GetFormAsync(int? id)
    {
        if (id is null or 0)
        {
            var rows = await _uow.BopYears.GetAllAsync();
            return new BopYearFormModel { Year = rows.Count == 0 ? FaDigits.TodayJalali().Year : rows[^1].Year + 1 };
        }

        var row = await _uow.BopYears.GetByIdAsync(id.Value);
        if (row is null)
            return null;

        return new BopYearFormModel
        {
            Id = row.Id,
            Year = row.Year,
            GoodsExports = row.GoodsExports,
            GoodsImports = row.GoodsImports,
            ServicesExports = row.ServicesExports,
            ServicesImports = row.ServicesImports,
            OilGasExports = row.OilGasExports,
            NonOilExports = row.NonOilExports,
            NetCapitalInflow = row.NetCapitalInflow
        };
    }

    public async Task<int> SaveAsync(BopYearFormModel form)
    {
        if (form.Year is < 1300 or > 1500)
            throw new BusinessRuleException("سال باید یک سال جلالی معتبر (۱۳۰۰ تا ۱۵۰۰) باشد.");

        if (form.GoodsExports is null || form.GoodsImports is null || form.ServicesExports is null
            || form.ServicesImports is null || form.OilGasExports is null || form.NonOilExports is null
            || form.NetCapitalInflow is null)
            throw new BusinessRuleException("همهٔ اقلام عددی الزامی هستند.");

        var duplicate = await _uow.BopYears.FindByYearAsync(form.Year, form.Id == 0 ? null : form.Id);
        if (duplicate is not null)
            throw new BusinessRuleException("برای این سال قبلاً رکورد ثبت شده است.");

        BopYear row;
        if (form.Id == 0)
        {
            row = new BopYear();
            await _uow.BopYears.AddAsync(row);
        }
        else
        {
            row = await _uow.BopYears.GetByIdAsync(form.Id)
                ?? throw new BusinessRuleException("رکورد سال موردنظر پیدا نشد.");
        }

        row.Year = form.Year;
        row.GoodsExports = form.GoodsExports.Value;
        row.GoodsImports = form.GoodsImports.Value;
        row.ServicesExports = form.ServicesExports.Value;
        row.ServicesImports = form.ServicesImports.Value;
        row.OilGasExports = form.OilGasExports.Value;
        row.NonOilExports = form.NonOilExports.Value;
        row.NetCapitalInflow = form.NetCapitalInflow.Value;

        await _uow.CompleteAsync();
        return row.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var row = await _uow.BopYears.GetByIdAsync(id)
            ?? throw new BusinessRuleException("رکورد سال موردنظر پیدا نشد.");

        await _uow.BopYears.DeleteAsync(row);
        await _uow.CompleteAsync();
    }
}

/// <summary>نمایش اعداد تراز پرداخت با ارقام فارسی و جداکنندهٔ اعشار فارسی.</summary>
public static class BopFormat
{
    public static string Number(decimal value) =>
        FaDigits.Digits(value.ToString("0.##", CultureInfo.InvariantCulture)).Replace('.', '٫');
}
