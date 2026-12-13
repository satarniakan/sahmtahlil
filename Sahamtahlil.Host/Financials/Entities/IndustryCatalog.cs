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

    /// <summary>
    /// نگاشت کد گروه صنعتی tsetmc به عناوین همین فهرست. کدهای اوراق، صندوق‌ها و حق تقدم‌ها
    /// عامداً نگاشته نشده‌اند (شرکت نیستند)؛ برایشان انتخاب دستی می‌ماند.
    /// </summary>
    public static readonly IReadOnlyDictionary<int, string> TsetmcGroupTitles = new Dictionary<int, string>
    {
        [1] = "کشاورزی، دامپروری و جنگلداری",
        [2] = "کشاورزی، دامپروری و جنگلداری",
        [10] = "استخراج زغال‌سنگ و کانه‌های فلزی",
        [13] = "استخراج زغال‌سنگ و کانه‌های فلزی",
        [11] = "استخراج سایر معادن",
        [14] = "استخراج سایر معادن",
        [15] = "صنایع غذایی (به‌جز قند و شکر)",
        [42] = "صنایع غذایی (به‌جز قند و شکر)",
        [38] = "قند و شکر",
        [17] = "منسوجات",
        [19] = "چرم و کفش",
        [20] = "چوب و محصولات چوبی",
        [21] = "کاغذ و محصولات کاغذی",
        [22] = "انتشارات و چاپ",
        [23] = "فرآورده‌های نفتی و کک",
        [24] = "مواد و محصولات شیمیایی",
        [43] = "مواد و محصولات شیمیایی",
        [44] = "مواد و محصولات شیمیایی",
        [25] = "لاستیک و پلاستیک",
        [27] = "فلزات اساسی",
        [26] = "دستگاه‌های برقی و الکترونیکی",
        [31] = "دستگاه‌های برقی و الکترونیکی",
        [32] = "دستگاه‌های برقی و الکترونیکی",
        [29] = "ماشین‌آلات و تجهیزات",
        [35] = "ماشین‌آلات و تجهیزات",
        [34] = "خودرو و ساخت قطعات",
        [33] = "وسایل اندازه‌گیری و پزشکی",
        [53] = "سیمان، آهک و گچ",
        [49] = "کاشی و سرامیک",
        [54] = "سایر محصولات کانی غیرفلزی",
        [28] = "محصولات فلزی فابریکی",
        [36] = "محصولات فلزی فابریکی",
        [70] = "انبوه‌سازی ساختمان و املاک",
        [40] = "تولید نیرو و انرژی",
        [41] = "تولید نیرو و انرژی",
        [64] = "اطلاعات و ارتباطات",
        [73] = "اطلاعات و ارتباطات",
        [72] = "رایانه و فعالیت‌های وابسته",
        [45] = "خدمات فنی و مهندسی",
        [71] = "خدمات فنی و مهندسی",
        [74] = "خدمات فنی و مهندسی",
        [55] = "هتل‌ها و رستوران‌ها",
        [51] = "حمل‌ونقل و انبارداری",
        [52] = "حمل‌ونقل و انبارداری",
        [60] = "حمل‌ونقل و انبارداری",
        [61] = "حمل‌ونقل و انبارداری",
        [63] = "حمل‌ونقل و انبارداری",
        [46] = "تجارت و بازرگانی",
        [47] = "تجارت و بازرگانی",
        [50] = "تجارت و بازرگانی",
        [39] = "شرکت‌های چند رشته‌ای صنعتی (هلدینگ)",
        [56] = "سرمایه‌گذاری‌ها",
        [58] = "واسطه‌گری‌های مالی و لیزینگ",
        [65] = "واسطه‌گری‌های مالی و لیزینگ",
        [67] = "واسطه‌گری‌های مالی و لیزینگ",
        [77] = "واسطه‌گری‌های مالی و لیزینگ",
        [57] = "بانک‌ها و مؤسسات اعتباری",
        [66] = "بیمه و صندوق‌های بازنشستگی",
        [82] = "سایر",
        [90] = "سایر",
        [93] = "سایر"
    };

    /// <summary>گزینهٔ صنعت متناسب با کد گروه صنعتی tsetmc؛ اگر نگاشته نشده باشد null.</summary>
    public static IndustryOption? FromTsetmcGroup(int? code)
    {
        if (code is not int c || !TsetmcGroupTitles.TryGetValue(c, out var title))
            return null;

        return All.FirstOrDefault(o => o.Title == title);
    }
}
