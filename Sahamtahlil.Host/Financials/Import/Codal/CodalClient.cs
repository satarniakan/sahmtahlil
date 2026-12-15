using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.WebUtilities;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Import.Codal;

public sealed class CodalException : Exception
{
    public int? Status { get; }

    public CodalException(string message, int? status = null) : base(message) => Status = status;
}

public sealed class CodalLetter
{
    public long TracingNo { get; init; }
    public string Symbol { get; init; } = "";
    public string CompanyName { get; init; } = "";
    public string Title { get; init; } = "";
    public string SentDate { get; init; } = "";
    public string? Url { get; init; }
    /// <summary>نام شرکت زیرمجموعه اگر اطلاعیه مال زیرمجموعه باشد؛ برای اطلاعیهٔ خود شرکت null.</summary>
    public string? IssuerName { get; init; }
    public bool IsSubsidiary => IssuerName is not null;
}

public sealed class CodalSearchResult
{
    public int Total { get; init; }
    public List<CodalLetter> Letters { get; init; } = [];
}

public sealed class CodalSheetRef
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
}

public sealed class CodalStatementsResult
{
    public string Url { get; init; } = "";
    public string? Title { get; set; }
    public int? PeriodMonths { get; set; }
    public string? PeriodEnd { get; set; }
    public bool Consolidated { get; set; }
    public string? UnitNote { get; set; }
    public List<CodalSheetRef> Sheets { get; } = [];
    public List<string[]> ConsolidatedRows { get; } = [];
    public List<string[]> SeparateRows { get; } = [];
    public List<string> Warnings { get; } = [];
}

public sealed class CodalActivityLine
{
    public string ProductName { get; init; } = "";
    public string? Section { get; init; }
    public string? Unit { get; init; }
    public decimal? ProductionQty { get; init; }
    public decimal? SalesQty { get; init; }
    public decimal? SalesPrice { get; init; }
    public decimal? SalesAmount { get; init; }
}

public sealed class CodalActivityResult
{
    public string Url { get; init; } = "";
    public string? Title { get; set; }
    public int? PeriodMonths { get; set; }
    public string? PeriodEnd { get; set; }
    public string? UnitNote { get; set; }
    public List<CodalActivityLine> Lines { get; set; } = [];
    public List<string> Warnings { get; } = [];
}

/// <summary>
/// خواندن گزارش‌های کدال: جستجوی اطلاعیه‌ها و استخراج جدول‌های صورت‌های مالی از صفحهٔ گزارش.
/// درخواست‌ها پشت سر هم و با فاصلهٔ زمانی فرستاده می‌شوند؛ کدال به درخواست‌های پشت سر هم حساس است.
/// </summary>
public sealed class CodalClient
{
    private const string SearchEndpoint = "https://search.codal.ir/api/search/v2/q";
    private const string Www = "https://www.codal.ir";
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTime _lastCall = DateTime.MinValue;

    private readonly HttpClient _http;

    public CodalClient()
    {
        var handler = PinnedDnsConnector.CreateHandler(FallbackIps);
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "fa-IR,fa;q=0.9,en;q=0.8");
    }

    // DNS شبکهٔ داخلی برای دامنه‌های کدال در بازه‌هایی کامل از کار می‌افتد؛
    // این IPها فقط در همان حالت جایگزین می‌شوند.
    private static readonly Dictionary<string, string> FallbackIps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["www.codal.ir"] = "185.117.205.17",
        ["search.codal.ir"] = "185.117.204.15"
    };

    public const int LetterTypeStatements = 6;
    public const int LetterTypeMonthlyActivity = 58;

    public async Task<CodalSearchResult> SearchAsync(
        string symbol, int letterType, string? fromDate, string? toDate,
        int pageNumber = 1, bool includeChildren = true, CancellationToken ct = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["Audited"] = "true",
            ["AuditorRef"] = "-1",
            ["Category"] = "-1",
            ["Childs"] = includeChildren ? "true" : "false",
            ["CompanyState"] = "-1",
            ["CompanyType"] = "-1",
            ["Consolidatable"] = "true",
            ["IsNotAudited"] = "false",
            ["Length"] = "-1",
            ["LetterType"] = letterType.ToString(),
            ["Mains"] = "true",
            ["NotAudited"] = "true",
            ["NotConsolidatable"] = "true",
            ["PageNumber"] = pageNumber.ToString(),
            ["Publisher"] = "false",
            ["ReportingType"] = "-1",
            ["search"] = "true",
            ["TracingNo"] = "-1",
            ["Symbol"] = symbol.Trim()
        };
        if (!string.IsNullOrWhiteSpace(fromDate))
            query["FromDate"] = fromDate;
        if (!string.IsNullOrWhiteSpace(toDate))
            query["ToDate"] = toDate;

        var url = QueryHelpers.AddQueryString(SearchEndpoint, query);
        var body = await GetAsync(url, isJson: true, referer: Www, origin: Www, ct);

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            throw new CodalException("پاسخ کدال ساختار مورد انتظار را نداشت. لطفاً کمی بعد دوباره تلاش کنید.");
        }

        using (doc)
        {
            var root = doc.RootElement;
            var total = root.TryGetProperty("Total", out var t) && t.TryGetInt32(out var ti) ? ti : 0;
            var letters = new List<CodalLetter>();
            if (root.TryGetProperty("Letters", out var arr) && arr.ValueKind == JsonValueKind.Array)
            {
                foreach (var x in arr.EnumerateArray())
                {
                    if (x.ValueKind != JsonValueKind.Object)
                        continue;
                    var title = Str(x, "Title");
                    letters.Add(new CodalLetter
                    {
                        TracingNo = Str(x, "TracingNo") is { Length: > 0 } tn && long.TryParse(tn, out var tl) ? tl : 0,
                        Symbol = Str(x, "Symbol"),
                        CompanyName = Str(x, "CompanyName"),
                        Title = title,
                        SentDate = Str(x, "SentDateTime"),
                        Url = Str(x, "Url") is { Length: > 0 } u ? u : null,
                        IssuerName = ExtractIssuer(title)
                    });
                }
            }

            return new CodalSearchResult { Total = total, Letters = letters };
        }
    }

    /// <summary>
    /// کدال اطلاعیهٔ زیرمجموعه را با نماد و نام شرکت مادر برمی‌گرداند و تنها نشانه،
    /// نام زیرمجموعه در انتهای عنوان داخل پرانتز است: «...(شرکت کانی سازان کیمیا)».
    /// </summary>
    private static readonly Regex SubsidiarySuffix = new(@"\(شرکت[^()]*\)\s*$", RegexOptions.Compiled);

    private static string? ExtractIssuer(string title)
    {
        var match = SubsidiarySuffix.Match(title);
        return match.Success ? match.Value.Trim('(', ')', ' ') : null;
    }

    /// <summary>
    /// دریافت سه برگهٔ لازم صورت مالی (سود و زیان، وضعیت مالی، جریان‌های نقدی) از یک لتر کدال.
    /// اگر برگه‌ای در دسترس نباشد بقیه خوانده می‌شود و هشدار ثبت می‌شود.
    /// </summary>
    public async Task<CodalStatementsResult> FetchStatementsAsync(string letterUrl, CancellationToken ct = default)
    {
        var (baseUrl, query) = SplitLink(letterUrl);

        var metaHtml = await GetAsync(QueryHelpers.AddQueryString(baseUrl, query), isJson: false, referer: null, origin: null, ct);
        if (metaHtml.Contains("Captcha.aspx", StringComparison.OrdinalIgnoreCase))
            throw new CodalException("کدال درخواست را به کپچا ارجاع داد؛ کمی بعد دوباره تلاش کنید.");

        var sheets = ExtractSheets(metaHtml);
        if (sheets.Count == 0)
            throw new CodalException("فهرست برگه‌های این گزارش در صفحه پیدا نشد (احتمالاً خطای موقت کدال).");

        var result = new CodalStatementsResult
        {
            Url = baseUrl + "?" + string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}")),
            UnitNote = ExtractLabel(metaHtml, "ctl00_pPriceNote")
        };
        result.Sheets.AddRange(sheets);

        foreach (var (keywords, label) in RequiredSheets)
        {
            var candidates = MatchSheets(sheets, keywords);
            if (candidates.Count == 0)
            {
                result.Warnings.Add($"برگهٔ «{label}» در این گزارش پیدا نشد.");
                continue;
            }

            // نامه‌های تلفیقی معمولاً هر صورت را در دو برگه دارند (تلفیقی و شرکت اصلی)؛ هر دو خوانده می‌شوند
            var consolidatedSheet = candidates.FirstOrDefault(s => s.Name.Contains("تلفیقی", StringComparison.Ordinal));
            var separateSheet = candidates.FirstOrDefault(s => !s.Name.Contains("تلفیقی", StringComparison.Ordinal));
            var picks = new List<(CodalSheetRef Sheet, bool Consolidated)>();
            if (consolidatedSheet is not null && separateSheet is not null)
            {
                picks.Add((consolidatedSheet, true));
                picks.Add((separateSheet, false));
            }
            else if (consolidatedSheet is not null)
            {
                picks.Add((consolidatedSheet, true));
                result.Warnings.Add($"برگهٔ «{label}» فقط نسخهٔ تلفیقی دارد؛ ارقام غیرتلفیقی این صورت استخراج نشد.");
            }
            else
            {
                picks.Add((separateSheet!, false));
            }

            foreach (var (sheet, isConsolidated) in picks)
            {
                try
                {
                    var page = await LoadSheetAsync(baseUrl, query, sheet.Id, ct);
                    if (result.Title is null)
                    {
                        result.Title = page.Title;
                        result.PeriodMonths = page.PeriodMonths;
                        result.PeriodEnd = page.PeriodEnd;
                        result.Consolidated = page.Consolidated;
                    }

                    (isConsolidated ? result.ConsolidatedRows : result.SeparateRows).AddRange(page.Rows);
                }
                catch (CodalException ex)
                {
                    result.Warnings.Add($"خواندن برگهٔ «{sheet.Name}» ممکن نشد: {ex.Message}");
                }
            }
        }

        if (result.Title is null)
            throw new CodalException("هیچ برگهٔ مالی از این گزارش خوانده نشد؛ کمی بعد دوباره تلاش کنید.");

        var figureCount = CountFigures(result);
        if (figureCount == 0)
            throw new CodalException("در جدول‌های این گزارش هیچ قلم مالی شناخته‌شده‌ای پیدا نشد.");

        return result;
    }

    /// <summary>
    /// دریافت گزارش فعالیت ماهانه: جدول «تولید و فروش» با ستون‌های دورهٔ یک‌ماههٔ منتهی به پایان ماه.
    /// </summary>
    public async Task<CodalActivityResult> FetchActivityAsync(string letterUrl, CancellationToken ct = default)
    {
        var (baseUrl, query) = SplitLink(letterUrl);
        var html = await GetAsync(QueryHelpers.AddQueryString(baseUrl, query), isJson: false, referer: null, origin: null, ct);

        if (html.Contains("Captcha.aspx", StringComparison.OrdinalIgnoreCase))
            throw new CodalException("کدال درخواست را به کپچا ارجاع داد؛ کمی بعد دوباره تلاش کنید.");

        var json = ExtractDatasource(html)
            ?? throw new CodalException("صفحهٔ این گزارش داده‌های جدول را برنگرداند (احتمالاً خطای موقت کدال).");

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var result = new CodalActivityResult
        {
            Url = baseUrl + "?" + string.Join("&", query.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value ?? "")}")),
            Title = Str(root, "title_Fa") is { Length: > 0 } title ? title : null,
            PeriodMonths = root.TryGetProperty("period", out var p) && p.TryGetInt32(out var pm) ? pm : null,
            PeriodEnd = Str(root, "periodEndToDate") is { Length: > 0 } pe ? pe : null,
            UnitNote = ExtractLabel(html, "ctl00_pPriceNote"),
            Lines = ParseActivityTable(root, out var activityWarnings)
        };
        foreach (var warning in activityWarnings)
            result.Warnings.Add(warning);

        if (result.Lines.Count == 0)
            throw new CodalException("جدول «تولید و فروش» در این گزارش پیدا نشد یا خالی بود.");

        return result;
    }

    private static List<CodalActivityLine> ParseActivityTable(JsonElement root, out List<string> warnings)
    {
        warnings = [];
        var lines = new List<CodalActivityLine>();

        if (!root.TryGetProperty("sheets", out var sheets) || sheets.ValueKind != JsonValueKind.Array)
            return lines;

        JsonElement? table = null;
        foreach (var sheet in sheets.EnumerateArray())
        {
            if (!sheet.TryGetProperty("tables", out var tables) || tables.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var candidate in tables.EnumerateArray())
            {
                var title = Str(candidate, "title_Fa");
                if (title.Contains("تولید", StringComparison.Ordinal) && title.Contains("فروش", StringComparison.Ordinal))
                {
                    table = candidate;
                    break;
                }
            }

            if (table is not null)
                break;
        }

        if (table is null)
        {
            warnings.Add("جدول «تولید و فروش» در این گزارش پیدا نشد.");
            return lines;
        }

        if (!table.Value.TryGetProperty("cells", out var cells) || cells.ValueKind != JsonValueKind.Array)
            return lines;

        var rows = new SortedDictionary<int, List<JsonElement>>();
        foreach (var cell in cells.EnumerateArray())
        {
            if (cell.ValueKind != JsonValueKind.Object)
                continue;
            var rowIndex = cell.TryGetProperty("rowSequence", out var rs) && rs.TryGetInt32(out var r) ? r : 0;
            if (!rows.TryGetValue(rowIndex, out var list))
                rows[rowIndex] = list = [];
            list.Add(cell);
        }

        var headerFound = false;
        string? section = null;

        foreach (var (_, rowCells) in rows)
        {
            var byColumn = rowCells
                .Where(c => !c.TryGetProperty("isVisible", out var v) || v.ValueKind != JsonValueKind.False)
                .GroupBy(c => c.TryGetProperty("columnSequence", out var cs) && cs.TryGetInt32(out var col) ? col : 0)
                .ToDictionary(g => g.Key, g => CellText(g.First().TryGetProperty("value", out var val) ? val : default));

            if (!byColumn.TryGetValue(1, out var nameColumn))
                nameColumn = "";

            if (!headerFound)
            {
                if (byColumn.Values.Any(v => v.Contains("نام محصول", StringComparison.Ordinal)))
                    headerFound = true;
                continue;
            }

            var name = nameColumn.Trim();
            if (name.Length == 0)
                continue;

            if (name.EndsWith(':'))
            {
                section = name.TrimEnd(':').Trim();
                continue;
            }

            if (name.StartsWith("جمع", StringComparison.Ordinal))
                continue;

            byColumn.TryGetValue(2, out var unit);
            if (string.IsNullOrWhiteSpace(unit))
                continue;

            var production = Num(byColumn.GetValueOrDefault(14));
            var salesQty = Num(byColumn.GetValueOrDefault(15));
            var price = Num(byColumn.GetValueOrDefault(16));
            var amount = Num(byColumn.GetValueOrDefault(17));

            if (production is null && salesQty is null && amount is null)
                continue;

            lines.Add(new CodalActivityLine
            {
                ProductName = name,
                Section = section,
                Unit = unit,
                ProductionQty = production,
                SalesQty = salesQty,
                SalesPrice = price,
                SalesAmount = amount
            });
        }

        return lines;
    }

    private static decimal? Num(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        var text = raw.Replace(",", "").Replace("٬", "").Replace("،", "").Trim();
        if (text.Length == 0 || text is "-" or "—")
            return null;

        var negative = text.StartsWith('(') && text.EndsWith(')');
        if (negative)
            text = text[1..^1];

        return decimal.TryParse(text, NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var value)
            ? negative ? -value : value
            : null;
    }

    private static readonly (string[] Keywords, string Label)[] RequiredSheets =
    [
        (["سود و زیان"], "صورت سود و زیان"),
        (["وضعیت مالی"], "صورت وضعیت مالی"),
        (["جریان"], "صورت جریان‌های نقدی")
    ];

    private static List<CodalSheetRef> MatchSheets(List<CodalSheetRef> sheets, string[] keywords) =>
        sheets.Where(s =>
            keywords.All(k => s.Name.Contains(k, StringComparison.Ordinal)) &&
            !s.Name.Contains("جامع", StringComparison.Ordinal))
        .ToList();

    private static int CountFigures(CodalStatementsResult result)
    {
        var map = new Dictionary<FinancialItem, decimal>();
        CodalExcelParser.MapRawRows(result.ConsolidatedRows, map);
        CodalExcelParser.MapRawRows(result.SeparateRows, map);
        return map.Count;
    }

    private sealed class PageData
    {
        public string? Title { get; init; }
        public int? PeriodMonths { get; init; }
        public string? PeriodEnd { get; init; }
        public bool Consolidated { get; init; }
        public string? UnitNote { get; init; }
        public List<CodalSheetRef> Sheets { get; init; } = [];
        public List<string[]> Rows { get; init; } = [];
    }

    private async Task<PageData> LoadSheetAsync(string baseUrl, Dictionary<string, string?> baseQuery, int? sheetId, CancellationToken ct)
    {
        var query = new Dictionary<string, string?>(baseQuery);
        if (sheetId is not null)
            query["sheetId"] = sheetId.Value.ToString();

        var url = QueryHelpers.AddQueryString(baseUrl, query);
        var html = await GetAsync(url, isJson: false, referer: null, origin: null, ct);

        if (html.Contains("Captcha.aspx", StringComparison.OrdinalIgnoreCase))
            throw new CodalException("کدال درخواست را به کپچا ارجاع داد؛ کمی بعد دوباره تلاش کنید.");

        var json = ExtractDatasource(html)
            ?? throw new CodalException("صفحهٔ این گزارش داده‌های جدول را برنگرداند (احتمالاً تغییر مسیر یا خطای موقت کدال).");

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        return new PageData
        {
            Title = Str(root, "title_Fa") is { Length: > 0 } title ? title : null,
            PeriodMonths = root.TryGetProperty("period", out var p) && p.TryGetInt32(out var pm) ? pm : null,
            PeriodEnd = Str(root, "periodEndToDate") is { Length: > 0 } pe ? pe : null,
            Consolidated = root.TryGetProperty("isConsolidated", out var c) && c.ValueKind == JsonValueKind.True,
            UnitNote = ExtractLabel(html, "ctl00_pPriceNote"),
            Sheets = ExtractSheets(html),
            Rows = ExtractRows(root)
        };
    }

    private async Task<string> GetAsync(string url, bool isJson, string? referer, string? origin, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            await Gate.WaitAsync(ct);
            HttpResponseMessage response;
            try
            {
                var gap = _lastCall + TimeSpan.FromSeconds(2.3) - DateTime.UtcNow;
                if (gap > TimeSpan.Zero)
                    await Task.Delay(gap, ct);

                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                if (isJson)
                {
                    request.Headers.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
                    request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "cors");
                    request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "empty");
                    if (referer is not null)
                    {
                        request.Headers.Referrer = new Uri(referer + "/");
                        request.Headers.TryAddWithoutValidation("Origin", origin);
                    }
                }
                else
                {
                    request.Headers.TryAddWithoutValidation("Accept",
                        "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
                    request.Headers.TryAddWithoutValidation("Sec-Fetch-Mode", "navigate");
                    request.Headers.TryAddWithoutValidation("Sec-Fetch-Dest", "document");
                    request.Headers.TryAddWithoutValidation("Sec-Fetch-Site", "none");
                }

                response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new CodalException("کدال به موقع پاسخ نداد. کمی بعد دوباره تلاش کنید.");
            }
            catch (HttpRequestException)
            {
                if (attempt < 2)
                {
                    await Task.Delay(2000, ct);
                    continue;
                }
                throw new CodalException("اتصال به کدال برقرار نشد. اتصال اینترنت (و دسترسی از داخل ایران) را بررسی کنید.");
            }
            finally
            {
                _lastCall = DateTime.UtcNow;
                Gate.Release();
            }

            using (response)
            {
                if ((int)response.StatusCode == 429)
                    throw new CodalException("کدال موقتاً درخواست‌های این اتصال را محدود کرده است (کد ۴۲۹). چند دقیقه صبر کنید و دوباره تلاش کنید.", 429);

                if ((int)response.StatusCode >= 500 && attempt < 2)
                {
                    await Task.Delay(2000, ct);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                    throw new CodalException($"کدال درخواست را رد کرد (کد {(int)response.StatusCode}).", (int)response.StatusCode);

                return await response.Content.ReadAsStringAsync(ct);
            }
        }
    }

    private static (string BaseUrl, Dictionary<string, string?> Query) SplitLink(string letterUrl)
    {
        var absolute = letterUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? letterUrl
            : Www + (letterUrl.StartsWith('/') ? letterUrl : "/" + letterUrl);

        var uri = new Uri(absolute);
        var baseUrl = $"{uri.Scheme}://{uri.Host}{uri.AbsolutePath}";
        var query = QueryHelpers.ParseQuery(uri.Query)
            .ToDictionary(kv => kv.Key, kv => (string?)kv.Value.ToString(), StringComparer.OrdinalIgnoreCase);
        return (baseUrl, query);
    }

    private static string? ExtractDatasource(string html)
    {
        const string marker = "var datasource = ";
        var i = html.IndexOf(marker, StringComparison.Ordinal);
        if (i < 0)
            return null;

        var start = i + marker.Length;
        var depth = 0;
        var inString = false;
        var escaped = false;
        for (var k = start; k < html.Length; k++)
        {
            var ch = html[k];
            if (inString)
            {
                if (escaped) escaped = false;
                else if (ch == '\\') escaped = true;
                else if (ch == '"') inString = false;
                continue;
            }

            if (ch == '"') inString = true;
            else if (ch is '{' or '[') depth++;
            else if (ch is '}' or ']')
            {
                depth--;
                if (depth == 0)
                    return html.Substring(start, k - start + 1);
            }
        }

        return null;
    }

    private static List<CodalSheetRef> ExtractSheets(string html)
    {
        var match = Regex.Match(html, "<select[^>]*name=\"ctl00\\$ddlTable\".*?</select>", RegexOptions.Singleline);
        if (!match.Success)
            return [];

        return Regex.Matches(match.Value, "<option[^>]*value=\"(-?\\d+)\"[^>]*>([^<]*)")
            .Select(m => new CodalSheetRef
            {
                Id = int.Parse(m.Groups[1].Value),
                Name = WebUtility.HtmlDecode(m.Groups[2].Value).Trim()
            })
            .ToList();
    }

    private static string? ExtractLabel(string html, string id)
    {
        var m = Regex.Match(html, $"id=\"{id}\"[^>]*>([^<]*)<");
        return m.Success ? WebUtility.HtmlDecode(m.Groups[1].Value).Trim() : null;
    }

    private static List<string[]> ExtractRows(JsonElement root)
    {
        var rows = new List<string[]>();
        if (!root.TryGetProperty("sheets", out var sheets) || sheets.ValueKind != JsonValueKind.Array)
            return rows;

        foreach (var sheet in sheets.EnumerateArray())
        {
            if (!sheet.TryGetProperty("tables", out var tables) || tables.ValueKind != JsonValueKind.Array)
                continue;

            foreach (var table in tables.EnumerateArray())
            {
                if (!table.TryGetProperty("cells", out var cells) || cells.ValueKind != JsonValueKind.Array)
                    continue;

                var byRow = new SortedDictionary<int, List<JsonElement>>();
                foreach (var cell in cells.EnumerateArray())
                {
                    if (cell.ValueKind != JsonValueKind.Object)
                        continue;
                    var rowIndex = cell.TryGetProperty("rowSequence", out var rs) && rs.TryGetInt32(out var r) ? r : 0;
                    if (!byRow.TryGetValue(rowIndex, out var list))
                        byRow[rowIndex] = list = [];
                    list.Add(cell);
                }

                foreach (var (_, line) in byRow)
                {
                    if (!line.Any(c => !c.TryGetProperty("isVisible", out var v) || v.ValueKind != JsonValueKind.False))
                        continue;

                    var values = line
                        .OrderBy(c => c.TryGetProperty("columnSequence", out var cs) && cs.TryGetInt32(out var col) ? col : 0)
                        .Select(c => c.TryGetProperty("value", out var v) ? CellText(v) : "")
                        .ToList();

                    while (values.Count > 0 && string.IsNullOrWhiteSpace(values[^1]))
                        values.RemoveAt(values.Count - 1);

                    if (values.Count > 0)
                        rows.Add([.. values]);
                }
            }
        }

        return rows;
    }

    private static string CellText(JsonElement v) => v.ValueKind switch
    {
        JsonValueKind.String => (v.GetString() ?? "").Trim(),
        JsonValueKind.Number => v.GetRawText(),
        _ => ""
    };

    private static string Str(JsonElement obj, string name)
    {
        if (!obj.TryGetProperty(name, out var v))
            return "";
        return v.ValueKind switch
        {
            JsonValueKind.String => (v.GetString() ?? "").Trim(),
            JsonValueKind.Number => v.GetRawText(),
            _ => ""
        };
    }
}
