using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using Sahamtahlil.Host.Financials.Import.Codal;

namespace Sahamtahlil.Host.Financials.Import;

public sealed class ParsedActivityFile
{
    public List<CodalActivityLine> Lines { get; } = [];
    public int? DetectedYear { get; set; }
    public int? DetectedMonth { get; set; }
    public List<string> Warnings { get; } = [];
}

/// <summary>
/// خواندن فایل اکسل گزارش فعالیت ماهانه کدال؛ جدول «تولید و فروش» با ستون‌های ماه جاری.
/// فایل‌های کدال یا xlsx واقعی‌اند یا HTML با پسوند xls (برای گزارش فعالیت هم همین‌طور است).
/// </summary>
public static class ActivityExcelParser
{
    public static ParsedActivityFile Parse(byte[] bytes)
    {
        var isZip = bytes.Length > 3 && bytes[0] == 0x50 && bytes[1] == 0x4B;
        return isZip ? ParseXlsx(bytes) : ParseHtml(Decode(bytes));
    }

    private static string Decode(byte[] bytes)
    {
        using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static ParsedActivityFile ParseHtml(string html)
    {
        var tables = new List<List<List<string>>>();

        foreach (Match table in Regex.Matches(html, "<table[^>]*>(.*?)</table>",
                     RegexOptions.Singleline | RegexOptions.IgnoreCase))
        {
            var rows = new List<List<string>>();
            foreach (Match row in Regex.Matches(table.Groups[1].Value, "<tr[^>]*>(.*?)</tr>",
                         RegexOptions.Singleline | RegexOptions.IgnoreCase))
            {
                var cells = Regex.Matches(row.Groups[1].Value, "<t[dh][^>]*>(.*?)</t[dh]>",
                        RegexOptions.Singleline | RegexOptions.IgnoreCase)
                    .Select(m => StripTags(m.Groups[1].Value))
                    .ToList();
                rows.Add(cells);
            }

            if (rows.Count > 0)
                tables.Add(rows);
        }

        return Build(tables);
    }

    private static ParsedActivityFile ParseXlsx(byte[] bytes)
    {
        var tables = new List<List<List<string>>>();

        using var workbook = new XLWorkbook(new MemoryStream(bytes));
        foreach (var sheet in workbook.Worksheets)
        {
            var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 0;
            var lastCol = sheet.LastColumnUsed()?.ColumnNumber() ?? 0;
            if (lastRow == 0 || lastCol == 0)
                continue;

            var rows = new List<List<string>>();
            for (var r = 1; r <= lastRow; r++)
            {
                var cells = new List<string>();
                for (var c = 1; c <= lastCol; c++)
                    cells.Add(sheet.Cell(r, c).GetFormattedString().Trim());
                rows.Add(cells);
            }

            tables.Add(rows);
        }

        return Build(tables);
    }

    private static ParsedActivityFile Build(List<List<List<string>>> tables)
    {
        var result = new ParsedActivityFile();

        List<List<string>>? table = null;
        var headerRow = -1;
        var subHeaderRow = -1;

        foreach (var candidate in tables)
        {
            for (var i = 0; i < Math.Min(candidate.Count, 10); i++)
            {
                var compact = candidate[i].Select(Compact).ToList();
                if (!compact.Contains("ناممحصول"))
                    continue;

                // در خروجی کدال، زیرعنوان‌های «تعداد تولید/فروش» در همان سطر «نام محصول» هستند.
                if (compact.Count(x => x == "تعدادتولید") >= 2)
                {
                    table = candidate;
                    headerRow = i;
                    subHeaderRow = i;
                    break;
                }

                for (var j = i + 1; j < Math.Min(candidate.Count, i + 4); j++)
                {
                    if (candidate[j].Count(x => Compact(x) == "تعدادتولید") >= 2)
                    {
                        table = candidate;
                        headerRow = i;
                        subHeaderRow = j;
                        break;
                    }
                }

                if (table is not null)
                    break;
            }

            if (table is not null)
                break;
        }

        if (table is null)
        {
            result.Warnings.Add("جدول «تولید و فروش» در فایل پیدا نشد؛ مطمئن شوید فایل اکسل گزارش فعالیت ماهانه کدال است.");
            return result;
        }

        var currentStart = DetectCurrentMonthStart(table[subHeaderRow]);
        if (currentStart is null)
        {
            currentStart = 13;
            result.Warnings.Add("چیدمان ستون‌های فایل مطابق نمونهٔ کدال نبود؛ ستون‌های ماه جاری با محل پیش‌فرض خوانده شد؛ مقادیر را بازبینی کنید.");
        }

        var start = currentStart.Value;
        DetectPeriod(result, table, headerRow);

        string? section = null;
        for (var i = subHeaderRow + 1; i < table.Count; i++)
        {
            var cells = table[i];
            if (cells.Count == 0)
                continue;

            var name = Clean(cells[0]);
            if (name.Length == 0)
                continue;

            var compact = Compact(name);
            if (compact is "ناممحصول" or "شرح" || compact.Contains("دورهماهه"))
                continue;

            if (name.EndsWith(':') || name.EndsWith('：'))
            {
                section = name.TrimEnd(':', '：').Trim();
                continue;
            }

            if (compact.StartsWith("جمع", StringComparison.Ordinal))
                continue;

            if (cells.Count <= start + 3)
                continue;

            var unit = Clean(cells[1]);
            if (unit.Length == 0)
                continue;

            var production = Num(cells[start]);
            var sales = Num(cells[start + 1]);
            var price = Num(cells[start + 2]);
            var amount = Num(cells[start + 3]);
            if (production is null && sales is null && price is null && amount is null)
                continue;

            result.Lines.Add(new CodalActivityLine
            {
                ProductName = name,
                Section = section,
                Unit = unit,
                ProductionQty = production,
                SalesQty = sales,
                SalesPrice = price,
                SalesAmount = amount
            });
        }

        if (result.Lines.Count == 0)
            result.Warnings.Add("در جدول «تولید و فروش» ردیف محصول معتبری پیدا نشد.");

        return result;
    }

    /// <summary>
    /// گروه ستون‌های ماه جاری: زیرعنوان‌های جدول به ترتیب «وضعیت قبلی، اصلاحات، وضعیت اصلاح‌شده،
    /// دورهٔ یک‌ماههٔ جاری، تجمعی جاری، دورهٔ مشابه سال قبل» تکرار می‌شوند و هر گروه با «تعداد تولید» شروع می‌شود.
    /// </summary>
    private static int? DetectCurrentMonthStart(List<string> subHeaders)
    {
        var starts = subHeaders
            .Select((cell, index) => (Compact(cell), index))
            .Where(x => x.Item1 == "تعدادتولید")
            .Select(x => x.index)
            .ToList();

        return starts.Count >= 4 ? starts[3] : null;
    }

    private static void DetectPeriod(ParsedActivityFile result, List<List<string>> table, int headerRow)
    {
        foreach (var cells in table.Skip(Math.Max(0, headerRow - 2)).Take(3))
        {
            foreach (var cell in cells)
            {
                var compact = Compact(cell);
                if (!compact.Contains("ماهه"))
                    continue;

                var date = Regex.Match(NormalizeDigits(cell), @"(?<!\d)(1[34]\d{2})\s*/\s*(\d{1,2})(?:\s*/\s*\d{1,2})?");
                if (date.Success &&
                    int.TryParse(date.Groups[1].Value, out var year) &&
                    int.TryParse(date.Groups[2].Value, out var month) &&
                    month is >= 1 and <= 12)
                {
                    result.DetectedYear = year;
                    result.DetectedMonth = month;
                    return;
                }
            }
        }
    }

    private static string Clean(string raw) =>
        WebUtility.HtmlDecode(raw)
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace("\u200c", " ")
            .Replace("\u200f", "")
            .Trim();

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

    private static decimal? Num(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var text = NormalizeDigits(raw).Replace(",", "").Replace("٬", "").Replace("،", "")
            .Replace("\u00a0", "").Replace(" ", "").Trim();
        if (text.Length == 0 || text is "-" or "—")
            return null;

        var negative = text.StartsWith('(') && text.EndsWith(')');
        if (negative)
            text = text[1..^1];

        return decimal.TryParse(text, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? negative ? -value : value
            : null;
    }
}
