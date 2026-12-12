using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Import;

public sealed class ParsedCodalFile
{
    public bool IsHtml { get; init; }
    public Dictionary<FinancialItem, decimal> Consolidated { get; } = new();
    public Dictionary<FinancialItem, decimal> Separate { get; } = new();
    public PeriodType? DetectedType { get; set; }
    public int? DetectedYear { get; set; }
    public int? DetectedMonth { get; set; }
    public List<string> Warnings { get; } = new();
}

/// <summary>
/// خواندن فایل اکسل کدال؛ هم xlsx واقعی و هم فایل‌های قدیمی که در واقع HTML با پسوند xls هستند.
/// فقط ستون دورهٔ جاری هر ردیف (اولین عدد) برداشته می‌شود و اقلام با تطبیق برچسب پیدا می‌شوند.
/// </summary>
public sealed class CodalExcelParser
{
    private static readonly Dictionary<FinancialItem, string[]> AliasSource = new()
    {
        [FinancialItem.Revenue] = ["درآمدهای عملیاتی", "درآمد عملیاتی"],
        [FinancialItem.CostOfSales] = ["بهای تمام شده درآمدهای عملیاتی", "بهای تمام شده فروش"],
        [FinancialItem.GrossProfit] = ["سود(زیان) ناخالص", "سود (زیان) ناخالص"],
        [FinancialItem.SgaExpenses] = ["هزینه های فروش، اداری و عمومی", "هزینه های فروش و اداری و عمومی", "هزینه های عمومی و اداری"],
        [FinancialItem.OtherOperatingIncome] = ["سایر درآمدهای عملیاتی", "سایر درآمد عملیاتی"],
        [FinancialItem.OperatingProfit] = ["سود(زیان) عملیاتی", "سود (زیان) عملیاتی"],
        [FinancialItem.FinanceCosts] = ["هزینه های مالی", "هزینههای مالی"],
        [FinancialItem.PreTaxProfit] =
            ["سود(زیان) عملیات در حال تداوم قبل از مالیات", "سود(زیان) قبل از مالیات", "سود (زیان) قبل از مالیات"],
        [FinancialItem.NetProfit] = ["سود(زیان) خالص", "سود (زیان) خالص", "سود(زیان) خالص دوره"],
        [FinancialItem.EpsBasic] = ["سود پایه هر سهم", "سود (زیان) پایه هر سهم"],
        [FinancialItem.TotalAssets] = ["جمع داراییها", "جمع دارایی ها"],
        [FinancialItem.CurrentAssets] = ["جمع داراییهای جاری", "جمع دارایی های جاری"],
        [FinancialItem.NonCurrentAssets] = ["جمع داراییهای غیرجاری", "جمع دارایی های غیرجاری"],
        [FinancialItem.Cash] = ["موجودی نقد"],
        [FinancialItem.Inventory] = ["موجودی مواد و کالا", "موجودی کالا"],
        [FinancialItem.AccountsReceivable] =
            ["حساب‌های دریافتنی تجاری", "حساب های دریافتنی تجاری", "دریافتنی‌های تجاری", "دریافتنی های تجاری"],
        [FinancialItem.TotalLiabilities] = ["جمع بدهیها", "جمع بدهی ها"],
        [FinancialItem.CurrentLiabilities] = ["جمع بدهیهای جاری", "جمع بدهی های جاری"],
        [FinancialItem.TotalEquity] = ["جمع حقوق مالکانه", "جمع حقوق صاحبان سهام"],
        [FinancialItem.ShareCapital] = ["سرمایه"],
        [FinancialItem.OperatingCashFlow] =
            ["جریان خالص ورود (خروج) نقد حاصل از فعالیتهای عملیاتی", "جریان نقد حاصل از فعالیتهای عملیاتی"],
        [FinancialItem.InvestingCashFlow] =
            ["جریان خالص ورود (خروج) نقد حاصل از فعالیتهای سرمایه گذاری", "جریان نقد حاصل از فعالیتهای سرمایه گذاری"],
        [FinancialItem.FinancingCashFlow] =
            ["جریان خالص ورود (خروج) نقد حاصل از فعالیتهای تامین مالی", "جریان نقد حاصل از فعالیتهای تامین مالی"],
        [FinancialItem.NetCashChange] = ["خالص افزایش (کاهش) در موجودی نقد", "خالص افزایش کاهش در موجودی نقد"]
    };

    private static readonly Dictionary<string, FinancialItem> Exact = new();
    private static readonly List<(string Alias, FinancialItem Item)> Containment = new();

    static CodalExcelParser()
    {
        foreach (var (item, aliases) in AliasSource)
        {
            foreach (var alias in aliases)
            {
                var compact = Compact(alias);
                if (compact.Length == 0)
                    continue;

                Exact.TryAdd(compact, item);
                if (compact.Length >= 8)
                    Containment.Add((compact, item));
            }
        }

        Containment.Sort((a, b) => b.Alias.Length.CompareTo(a.Alias.Length));
    }

    public ParsedCodalFile Parse(byte[] bytes)
    {
        var isZip = bytes.Length > 3 && bytes[0] == 0x50 && bytes[1] == 0x4B;
        return isZip ? ParseXlsx(bytes) : ParseHtml(DecodeText(bytes));
    }

    private static string DecodeText(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private ParsedCodalFile ParseHtml(string html)
    {
        var result = new ParsedCodalFile { IsHtml = true };
        var consolidatedMode = true;
        var rows = new List<(List<string> Cells, bool Consolidated)>();

        foreach (Match table in Regex.Matches(html, "<table[^>]*>(.*?)</table>",
                     RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var tableText = StripTags(table.Groups[1].Value);
            if (tableText.Contains("غیرتلفیقی", StringComparison.Ordinal))
                consolidatedMode = false;
            else if (tableText.Contains("تلفیقی", StringComparison.Ordinal))
                consolidatedMode = true;

            foreach (Match row in Regex.Matches(table.Groups[1].Value, "<tr[^>]*>(.*?)</tr>",
                         RegexOptions.Singleline | RegexOptions.IgnoreCase))
            {
                var cells = Regex.Matches(row.Groups[1].Value, "<t[dh][^>]*>(.*?)</t[dh]>",
                        RegexOptions.Singleline | RegexOptions.IgnoreCase)
                    .Select(m => StripTags(m.Groups[1].Value))
                    .ToList();

                if (cells.Count >= 2)
                    rows.Add((cells, consolidatedMode));
            }
        }

        MapRows(rows, result);
        DetectHeader(result, StripTags(html));
        Finish(result);
        return result;
    }

    private ParsedCodalFile ParseXlsx(byte[] bytes)
    {
        var result = new ParsedCodalFile { IsHtml = false };
        var rows = new List<(List<string> Cells, bool Consolidated)>();

        using var workbook = new XLWorkbook(new MemoryStream(bytes));

        foreach (var sheet in workbook.Worksheets)
        {
            var consolidatedMode = true;

            foreach (var row in sheet.RowsUsed())
            {
                var cells = row.CellsUsed().Select(c => c.GetFormattedString().Trim()).ToList();
                var rowText = string.Join(" ", cells);

                if (rowText.Contains("غیرتلفیقی", StringComparison.Ordinal))
                    consolidatedMode = false;
                else if (rowText.Contains("تلفیقی", StringComparison.Ordinal))
                    consolidatedMode = true;

                if (cells.Count >= 2)
                    rows.Add((cells, consolidatedMode));
            }
        }

        var plain = string.Join("\n", workbook.Worksheets
            .SelectMany(s => s.RowsUsed().Take(60).Select(r => string.Join(" ", r.CellsUsed().Select(c => c.GetFormattedString())))));

        MapRows(rows, result);
        DetectHeader(result, plain);
        Finish(result);
        return result;
    }

    /// <summary>
    /// دو مرحله: اول برچسب‌های دقیق (تا «جمع بدهی‌ها» با «جمع بدهی‌های غیرجاری» قاطی نشود)،
    /// بعد تطبیق نسبی برای اقلامی که هنوز پیدا نشده‌اند.
    /// </summary>
    private static void MapRows(List<(List<string> Cells, bool Consolidated)> rows, ParsedCodalFile result)
    {
        foreach (var (cells, consolidated) in rows)
            MapRow(cells, consolidated ? result.Consolidated : result.Separate, exactOnly: true);

        foreach (var (cells, consolidated) in rows)
            MapRow(cells, consolidated ? result.Consolidated : result.Separate, exactOnly: false);
    }

    /// <summary>
    /// نگاشت سطرهای خام (مثلاً جدول‌های برگهٔ کدال) به اقلام مالی؛ همان منطق دو مرحله‌ای فایل اکسل.
    /// </summary>
    public static void MapRawRows(IEnumerable<IReadOnlyList<string>> rows, Dictionary<FinancialItem, decimal> target)
    {
        var list = rows.Select(r => r.ToList()).ToList();
        foreach (var cells in list)
            MapRow(cells, target, exactOnly: true);
        foreach (var cells in list)
            MapRow(cells, target, exactOnly: false);
    }

    private static void MapRow(List<string> cells, Dictionary<FinancialItem, decimal> target, bool exactOnly)
    {
        var labelIndex = -1;
        for (var i = 0; i < cells.Count; i++)
        {
            if (cells[i].Length >= 3 && cells[i].Any(char.IsLetter))
            {
                labelIndex = i;
                break;
            }
        }

        if (labelIndex < 0)
            return;

        var item = MatchItem(cells[labelIndex], exactOnly);
        if (item is null || target.ContainsKey(item.Value))
            return;

        for (var i = labelIndex + 1; i < cells.Count; i++)
        {
            var value = ParseNumber(cells[i]);
            if (value is not null)
            {
                target[item.Value] = value.Value;
                return;
            }
        }
    }

    private static FinancialItem? MatchItem(string label, bool exactOnly)
    {
        var compact = Compact(label);
        if (compact.Length < 3)
            return null;

        if (Exact.TryGetValue(compact, out var exact))
            return exact;

        if (exactOnly)
            return null;

        foreach (var (alias, item) in Containment)
        {
            if (compact.Contains(alias, StringComparison.Ordinal) ||
                (compact.Length >= 10 && alias.Contains(compact, StringComparison.Ordinal)))
                return item;
        }

        return null;
    }

    private static void DetectHeader(ParsedCodalFile result, string plain)
    {
        var sliced = plain.Length > 6000 ? plain[..6000] : plain;

        var date = Regex.Match(NormalizeDigits(sliced), @"(?<!\d)(1[34]\d{2})\s*/\s*(\d{1,2})(?:\s*/\s*\d{1,2})?");
        if (date.Success &&
            int.TryParse(date.Groups[1].Value, out var year) &&
            int.TryParse(date.Groups[2].Value, out var month) &&
            month is >= 1 and <= 12)
        {
            result.DetectedYear = year;
            result.DetectedMonth = month;
        }

        if (sliced.Contains("نه ماهه", StringComparison.Ordinal) || sliced.Contains("نهماهه", StringComparison.Ordinal))
            result.DetectedType = PeriodType.NineMonth;
        else if (sliced.Contains("شش ماهه", StringComparison.Ordinal) || sliced.Contains("ششماهه", StringComparison.Ordinal))
            result.DetectedType = PeriodType.HalfYear;
        else if (sliced.Contains("سه ماهه", StringComparison.Ordinal) || sliced.Contains("سهماهه", StringComparison.Ordinal))
            result.DetectedType = PeriodType.ThreeMonth;
        else if (sliced.Contains("سالانه", StringComparison.Ordinal) || sliced.Contains("دوره مالی ۱۲ ماهه", StringComparison.Ordinal))
            result.DetectedType = PeriodType.Annual;
        else if (sliced.Contains("ماهانه", StringComparison.Ordinal))
            result.DetectedType = PeriodType.Monthly;
        else if (result.DetectedMonth is 3 or 6 or 9 or 12)
        {
            result.DetectedType = result.DetectedMonth switch
            {
                3 => PeriodType.ThreeMonth,
                6 => PeriodType.HalfYear,
                9 => PeriodType.NineMonth,
                _ => PeriodType.Annual
            };
            result.Warnings.Add("نوع دوره از تاریخ سربرگ حدس زده شد؛ در مرحله بازبینی بررسی کنید.");
        }
    }

    private static void Finish(ParsedCodalFile result)
    {
        if (result.Consolidated.Count == 0 && result.Separate.Count == 0)
            result.Warnings.Add("هیچ قلم شناخته‌شده‌ای در فایل پیدا نشد؛ لطفاً مقادیر را دستی وارد کنید.");

        if (result.Consolidated.Count == 0 && result.Separate.Count > 0)
            result.Warnings.Add("صورت‌های تلفیقی در فایل پیدا نشد؛ فقط غیرتلفیقی استخراج شد.");

        if (result.Separate.Count == 0 && result.Consolidated.Count > 0)
            result.Warnings.Add("صورت‌های غیرتلفیقی در فایل پیدا نشد؛ فقط تلفیقی استخراج شد.");
    }

    private static string StripTags(string html)
    {
        var noTags = Regex.Replace(html, "<[^>]+>", " ");
        return Regex.Replace(WebUtility.HtmlDecode(noTags), @"\s+", " ").Trim();
    }

    private static string NormalizeDigits(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var ch in text)
        {
            builder.Append(ch switch
            {
                >= '۰' and <= '۹' => (char)('0' + (ch - '۰')),
                >= '٠' and <= '٩' => (char)('0' + (ch - '٠')),
                _ => ch
            });
        }

        return builder.ToString();
    }

    private static string Compact(string text)
    {
        var normalized = NormalizeDigits(text)
            .Replace('ي', 'ی')
            .Replace('ى', 'ی')
            .Replace('ك', 'ک')
            .Replace('ة', 'ه')
            .Replace('أ', 'ا')
            .Replace('إ', 'ا')
            .Replace('آ', 'ا');

        var builder = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (char.IsLetterOrDigit(ch))
                builder.Append(ch);
        }

        return builder.ToString();
    }

    private static decimal? ParseNumber(string raw)
    {
        var text = NormalizeDigits(raw).Trim();
        if (text.Length == 0)
            return null;

        var negative = text.StartsWith('(') && text.EndsWith(')');
        text = text.Trim('(', ')')
            .Replace(",", "")
            .Replace("٬", "")
            .Replace("\u00a0", "")
            .Replace(" ", "")
            .Replace("−", "-");

        if (!Regex.IsMatch(text, @"^-?\d+(\.\d+)?$"))
            return null;

        if (!decimal.TryParse(text, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out var value))
            return null;

        return negative ? -Math.Abs(value) : value;
    }
}
