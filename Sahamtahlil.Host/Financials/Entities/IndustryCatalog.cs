using Sahamtahlil.Domain.Queries;

namespace Sahamtahlil.Host.Financials.Entities;

public sealed record IndustryOption(string Title, CompanyProfile SuggestedProfile);

/// <summary>
/// فهرست گروه‌های صنعتی ناشران بورس/کدال. کاربر از این فهرست انتخاب می‌کند و
/// سامانه پروفایل تحلیلی متناسب را پیشنهاد می‌دهد (قابل تغییر توسط کاربر).
/// </summary>
public static class IndustryCatalog
{
    public static readonly IReadOnlyList<IndustryOption> All =
    [
        new("کشاورزی، دامپروری و جنگلداری", CompanyProfile.Production),
        new("استخراج زغال‌سنگ و کانه‌های فلزی", CompanyProfile.Production),
        new("استخراج سایر معادن", CompanyProfile.Production),
        new("صنایع غذایی (به‌جز قند و شکر)", CompanyProfile.Production),
        new("قند و شکر", CompanyProfile.Production),
        new("نوشیدنی‌ها", CompanyProfile.Production),
        new("توتون و تنباکو", CompanyProfile.Production),
        new("منسوجات", CompanyProfile.Production),
        new("چرم و کفش", CompanyProfile.Production),
        new("چوب و محصولات چوبی", CompanyProfile.Production),
        new("کاغذ و محصولات کاغذی", CompanyProfile.Production),
        new("انتشارات و چاپ", CompanyProfile.Production),
        new("فرآورده‌های نفتی و کک", CompanyProfile.Production),
        new("مواد و محصولات شیمیایی", CompanyProfile.Production),
        new("لاستیک و پلاستیک", CompanyProfile.Production),
        new("فلزات اساسی", CompanyProfile.Production),
        new("ماشین‌آلات و تجهیزات", CompanyProfile.Production),
        new("دستگاه‌های برقی و الکترونیکی", CompanyProfile.Production),
        new("خودرو و ساخت قطعات", CompanyProfile.Production),
        new("وسایل اندازه‌گیری و پزشکی", CompanyProfile.Production),
        new("سیمان، آهک و گچ", CompanyProfile.Production),
        new("کاشی و سرامیک", CompanyProfile.Production),
        new("شیشه و محصولات شیشه‌ای", CompanyProfile.Production),
        new("سایر محصولات کانی غیرفلزی", CompanyProfile.Production),
        new("محصولات فلزی فابریکی", CompanyProfile.Production),
        new("انبوه‌سازی ساختمان و املاک", CompanyProfile.Production),
        new("تولید نیرو و انرژی", CompanyProfile.Production),
        new("اطلاعات و ارتباطات", CompanyProfile.Production),
        new("رایانه و فعالیت‌های وابسته", CompanyProfile.Production),
        new("خدمات فنی و مهندسی", CompanyProfile.Production),
        new("خدمات درمانی", CompanyProfile.Production),
        new("هتل‌ها و رستوران‌ها", CompanyProfile.Production),
        new("حمل‌ونقل و انبارداری", CompanyProfile.Trading),
        new("تجارت و بازرگانی", CompanyProfile.Trading),
        new("شرکت‌های چند رشته‌ای صنعتی (هلدینگ)", CompanyProfile.Investment),
        new("سرمایه‌گذاری‌ها", CompanyProfile.Investment),
        new("سرمایه‌گذاری خارجی", CompanyProfile.Investment),
        new("واسطه‌گری‌های مالی و لیزینگ", CompanyProfile.Investment),
        new("بانک‌ها و مؤسسات اعتباری", CompanyProfile.Investment),
        new("بیمه و صندوق‌های بازنشستگی", CompanyProfile.Investment),
        new("سایر", CompanyProfile.Production)
    ];

    public static CompanyProfile SuggestProfile(string? industry)
    {
        if (string.IsNullOrWhiteSpace(industry))
            return CompanyProfile.Production;

        var key = PersianSearch.Normalize(industry).Trim();
        var exact = All.FirstOrDefault(o =>
            string.Equals(PersianSearch.Normalize(o.Title).Trim(), key, StringComparison.Ordinal));

        return exact?.SuggestedProfile ?? CompanyProfile.Production;
    }
}
