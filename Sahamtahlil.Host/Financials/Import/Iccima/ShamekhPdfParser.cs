using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Sahamtahlil.Host.Financials.Import.Iccima;

public sealed class ShamekhPdfValues
{
    public decimal? HeadlineAdjusted { get; init; }
    public decimal? HeadlineUnadjusted { get; init; }
    public decimal? IndustryAdjusted { get; init; }
    public decimal? IndustryUnadjusted { get; init; }
}

public sealed class ShamekhTitleInfo
{
    public int? PeriodYear { get; init; }
    public int? PeriodMonth { get; init; }
    public int? PeriodNo { get; init; }
}

/// <summary>یک لینک گزارش در صفحهٔ فهرست اتاق.</summary>
public sealed record ShamekhListingEntry(string Title, string PostUrl);

/// <summary>
/// خواندن اعداد گزارش ماهانهٔ شامخ از PDF اتاق ایران.
/// <para>
/// متن PDF با ترتیب بصری راست‌به‌چپ استخراج می‌شود: کلمه‌های فارسی برعکس‌اند
/// («تعنص شخب خماش» = «شامخ بخش صنعت») ولی عددها سالم می‌آیند («45/7»).
/// پس به‌جای بازسازی کل جمله، هر برچسب را در دو شکلِ برعکس و معمولی می‌شناسیم
/// و عدد را از سمت راستِ برچسب برمی‌داریم.
/// </para>
/// </summary>
public static class ShamekhPdfParser
{
    private static readonly Regex NumberPattern = new(@"(?<![\d/])\d{1,3}(?:[./]\d{1,2})?(?![\d/])", RegexOptions.Compiled);

    private static readonly Regex AnchorPattern = new(
        @"<a\s[^>]*href\s*=\s*[""']([^""']+)[""'][^>]*>(.*?)</a>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ListingTitlePattern = new(
        @"طرح شاخص مدیران خرید", RegexOptions.Compiled);

    public static string ExtractText(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        var sb = new StringBuilder();
        foreach (var page in document.GetPages().Take(2))
        {
            sb.AppendLine(ContentOrderTextExtractor.GetText(page));
        }
        return sb.ToString();
    }

    public static ShamekhPdfValues ParseText(string text)
    {
        var lines = Normalize(text)
            .Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0)
            .ToList();

        var industry = FindPair(lines, IsIndustryAnchor);
        var headline = FindPair(lines, IsHeadlineAnchor);

        return new ShamekhPdfValues
        {
            IndustryAdjusted = industry.Adjusted,
            IndustryUnadjusted = industry.Unadjusted,
            HeadlineAdjusted = headline.Adjusted,
            HeadlineUnadjusted = headline.Unadjusted
        };
    }

    public static ShamekhTitleInfo ParseTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            return new ShamekhTitleInfo();

        var t = Normalize(title);
        t = t.Replace('\u200c', ' ').Replace('\u200f', ' ').Replace('\u200e', ' ');

        var month = MonthPattern.Match(t);
        var period = Regex.Match(t, @"دوره\s*[_-]?\s*(\d{1,3})");

        int? year = null, monthNo = null, periodNo = null;

        if (month.Success)
        {
            // بعضی عنوان‌های سایت سال را سه‌رقمی تایپ کرده‌اند («شهریور404» = ۱۴۰۴)
            var rawYear = month.Groups[2].Value;
            if (rawYear.Length == 3)
                rawYear = "1" + rawYear;

            if (int.TryParse(rawYear, out var y) && InRange(y))
            {
                year = y;
                monthNo = MonthIndex(month.Groups[1].Value);
            }
        }

        if (period.Success && int.TryParse(period.Groups[1].Value, out var p) && p is > 0 and < 500)
            periodNo = p;

        return new ShamekhTitleInfo { PeriodYear = year, PeriodMonth = monthNo, PeriodNo = periodNo };
    }

    /// <summary>آیا متن صفحه، فهرست گزارش‌های شامخ است (نه یک گزارش)؟</summary>
    public static bool LooksLikeListing(string html) =>
        AnchorPattern.Matches(html)
            .Select(m => StripTags(m.Groups[2].Value))
            .Count(t => ListingTitlePattern.IsMatch(t)) >= 2;

    /// <summary>لینک همهٔ گزارش‌های ماهانهٔ شامخ در صفحهٔ فهرست اتاق (به‌ترتیب صفحه).</summary>
    public static List<ShamekhListingEntry> ParseListing(string html, string baseUrl)
    {
        var entries = new List<ShamekhListingEntry>();
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var baseUri))
            return entries;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in AnchorPattern.Matches(html))
        {
            var href = System.Net.WebUtility.HtmlDecode(match.Groups[1].Value).Trim();
            var title = StripTags(match.Groups[2].Value);

            if (title.Trim() is "طرح شامخ" or "شامخ")
                continue; // لینک ناوبری به خودِ فهرست

            if (!title.Contains("شاخص مدیران خرید") &&
                !title.Contains("PMI", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!Uri.TryCreate(baseUri, href, out var uri) ||
                uri.AbsolutePath.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                continue;

            if (!seen.Add(uri.ToString()))
                continue;

            entries.Add(new ShamekhListingEntry(title, uri.ToString()));
        }

        return entries;
    }

    private static readonly Regex MonthPattern = new(
        @"(?<!\p{L})(فروردین|اردیبهشت|خرداد|تیر|مرداد|شهریور|مهر|آبان|آذر|دی|بهمن|اسفند)\s*(?:ماه)?\s*[_-]?\s*(\d{3,4})",
        RegexOptions.Compiled);

    private static bool InRange(int year) => year is >= 1300 and <= 1500;

    private static int? MonthIndex(string name) => name switch
    {
        "فروردین" => 1,
        "اردیبهشت" => 2,
        "خرداد" => 3,
        "تیر" => 4,
        "مرداد" => 5,
        "شهریور" => 6,
        "مهر" => 7,
        "آبان" => 8,
        "آذر" => 9,
        "دی" => 10,
        "بهمن" => 11,
        "اسفند" => 12,
        _ => null
    };

    // ——— تشخیص برچسب‌ها (هم متن برعکسِ استخراج PdfPig و هم متن معمولی) ———

    private static bool IsIndustryAnchor(string line) =>
        Has(line, "خماش", "شامخ") && Has(line, "تعنص", "صنعت");

    private static bool IsHeadlineAnchor(string line) =>
        Has(line, "خماش", "شامخ") && Has(line, "داصتقا", "اقتصاد");

    private static bool Has(string line, params string[] tokens) => tokens.Any(line.Contains);

    private static bool HasAdjustedLabel(string line) =>
        line.Contains("هدش یلصف لیدعت") || line.Contains("تعدیل فصلی شده");

    private static bool HasUnadjustedLabel(string line) =>
        line.Contains("هدشن یلصف لیدعت") || line.Contains("تعدیل فصلی نشده");

    private static (decimal? Adjusted, decimal? Unadjusted) FindPair(List<string> lines, Func<string, bool> anchor)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            if (!anchor(lines[i]))
                continue;

            // ردیف جفتِ مقدارها معمولاً بلافاصله بعد از عنوان بخش است.
            for (var j = i; j < Math.Min(lines.Count, i + 5); j++)
            {
                var line = lines[j];
                if (HasAdjustedLabel(line) || HasUnadjustedLabel(line))
                {
                    var adjusted = HasAdjustedLabel(line) ? ValueBefore(line, "هدش یلصف لیدعت", "تعدیل فصلی شده") : null;
                    var unadjusted = HasUnadjustedLabel(line) ? ValueBefore(line, "هدشن یلصف لیدعت", "تعدیل فصلی نشده") : null;

                    if (adjusted is not null || unadjusted is not null)
                        return (adjusted, unadjusted);
                }
            }
        }

        return (null, null);
    }

    private static decimal? ValueBefore(string line, params string[] labels)
    {
        foreach (var label in labels)
        {
            var idx = line.IndexOf(label, StringComparison.Ordinal);
            if (idx > 0)
                return LastNumber(line[..idx]);
        }
        return null;
    }

    private static decimal? LastNumber(string text)
    {
        var matches = NumberPattern.Matches(text);
        for (var i = matches.Count - 1; i >= 0; i--)
        {
            var raw = matches[i].Value.Replace('/', '.');
            if (!decimal.TryParse(raw, System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture, out var value))
                continue;

            // سال‌های شمسی (مثل ۱۴۰۵) نباید به‌عنوان شامخ برداشته شوند.
            if (value is >= 0 and <= 100)
                return value;
        }
        return null;
    }

    /// <summary>ارقام فارسی/عربی → لاتین، «٫» → نقطه، حذف نشانه‌های جهت.</summary>
    public static string Normalize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            var c = ch;
            var code = (int)c;
            if (code is >= 0x06F0 and <= 0x06F9) c = (char)(code - 0x06F0 + '0');
            else if (code is >= 0x0660 and <= 0x0669) c = (char)(code - 0x0660 + '0');
            else if (c == '\u066B') c = '.';
            else if (c is '\u200E' or '\u200F' or '\u202A' or '\u202B' or '\u202C' or '\u200B') continue;

            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string StripTags(string html) =>
        System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "))
            .Replace('\u00a0', ' ')
            .Trim();
}
