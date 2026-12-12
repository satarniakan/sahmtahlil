using Sahamtahlil.Domain.Queries;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>پروفایل تحلیلی شرکت؛ تعیین می‌کند کدام اقلام و شاخص‌ها معنا دارند.</summary>
public enum CompanyProfile
{
    Production = 1,
    Trading = 2,
    Investment = 3
}

public static class CompanyProfileInfo
{
    public static readonly IReadOnlyList<CompanyProfile> All =
        [CompanyProfile.Production, CompanyProfile.Trading, CompanyProfile.Investment];

    public static string Title(this CompanyProfile profile) => profile switch
    {
        CompanyProfile.Production => "تولیدی",
        CompanyProfile.Trading => "بازرگانی",
        CompanyProfile.Investment => "سرمایه‌گذاری / هلدینگ",
        _ => "نامشخص"
    };

    public static string Description(this CompanyProfile profile) => profile switch
    {
        CompanyProfile.Production => "محصول تولید می‌کند؛ بهای تمام‌شده، موجودی و حاشیه سود ناخالص مهم است.",
        CompanyProfile.Trading => "کالا را می‌خرد و می‌فروشد؛ حاشیه سود و گردش موجودی مهم است.",
        CompanyProfile.Investment => "درآمد اصلی از سود سرمایه‌گذاری‌ها و سهام است؛ بهای تمام‌شده و حاشیه ناخالص معنا ندارد.",
        _ => ""
    };

    /// <summary>پیشنهاد پروفایل از روی صنعت انتخابی و در نبود آن، از روی نام شرکت.</summary>
    public static CompanyProfile Guess(string? name, string? industry)
    {
        var industryKnown = IndustryCatalog.All.Any(o =>
            string.Equals(PersianSearch.Normalize(o.Title).Trim(),
                PersianSearch.Normalize(industry).Trim(), StringComparison.Ordinal));
        if (industryKnown)
            return IndustryCatalog.SuggestProfile(industry);

        var text = PersianSearch.Normalize($"{name} {industry}").Replace(" ", "");

        if (Contains(text, "سرمایه‌گذاری", "هلدینگ", "سهام عدالت", "لیزینگ", "بیمه", "بانک"))
            return CompanyProfile.Investment;

        if (Contains(text, "بازرگانی", "پخش", "تجارت", "واردات", "صادرات"))
            return CompanyProfile.Trading;

        return CompanyProfile.Production;
    }

    private static bool Contains(string text, params string[] words) =>
        words.Any(w => text.Contains(PersianSearch.Normalize(w).Replace(" ", ""), StringComparison.Ordinal));
}
