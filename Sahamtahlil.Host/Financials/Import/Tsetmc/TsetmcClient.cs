using System.Text.Json;
using Sahamtahlil.Domain.Queries;

namespace Sahamtahlil.Host.Financials.Import.Tsetmc;

public sealed class TsetmcException : Exception
{
    public TsetmcException(string message) : base(message) { }
}

public sealed class TsetmcInstrument
{
    public string InsCode { get; init; } = "";
    public string Symbol { get; init; } = "";
    public string Name { get; init; } = "";
    public string Market { get; init; } = "";
}

/// <summary>
/// جستجوی نماد و نام شرکت در tsetmc؛ همان سرویس عمومی بدون کلیدِ buscador تست‌ام‌سی
/// که با بخشی از نام شرکت هم نماد دقیق را برمی‌گرداند. سهام عادی بورس و فرابورس (flow=۱ و ۲) نگه داشته می‌شود.
/// </summary>
public sealed class TsetmcClient
{
    private const string SearchBase = "https://cdn.tsetmc.com/api/Instrument/GetInstrumentSearch/";
    private const string InfoBase = "https://cdn.tsetmc.com/api/Instrument/GetInstrumentInfo/";

    // DNS محلی برای این دامنه هم ناپایدار است؛ آخرین IP سالم cdn.tsetmc.com
    private static readonly Dictionary<string, string> FallbackIps = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cdn.tsetmc.com"] = "212.16.75.245"
    };

    private readonly HttpClient _http;

    public TsetmcClient()
    {
        var handler = PinnedDnsConnector.CreateHandler(FallbackIps, TimeSpan.FromSeconds(10));
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(12) };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json, text/plain, */*");
    }

    public async Task<List<TsetmcInstrument>> SearchAsync(string query, CancellationToken ct = default)
    {
        var normalized = PersianSearch.Normalize(query).Trim();
        if (normalized.Length < 2)
            return [];

        var url = SearchBase + Uri.EscapeDataString(normalized);
        var body = await GetAsync(url, ct);

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            throw new TsetmcException("پاسخ سرویس نمادها ساختار مورد انتظار را نداشت.");
        }

        using (doc)
        {
            var results = new List<TsetmcInstrument>();
            if (!doc.RootElement.TryGetProperty("instrumentSearch", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return results;

            foreach (var x in arr.EnumerateArray())
            {
                if (x.ValueKind != JsonValueKind.Object)
                    continue;

                var flow = x.TryGetProperty("flow", out var f) && f.TryGetInt32(out var fi) ? fi : 0;
                if (flow is not (1 or 2))
                    continue;

                var name = Str(x, "lVal30");
                var symbol = Str(x, "lVal18AFC");
                if (name.Length == 0 || symbol.Length == 0)
                    continue;

                // حق تقدم («ح . فولاد مبارکه») و اوراق شرکت نیستند
                if (name.StartsWith("ح .", StringComparison.Ordinal) || name.StartsWith("ح.", StringComparison.Ordinal))
                    continue;

                results.Add(new TsetmcInstrument
                {
                    InsCode = Str(x, "insCode"),
                    Symbol = symbol,
                    Name = PersianSearch.Normalize(name),
                    Market = flow == 2 ? "فرابورس" : "بورس"
                });

                if (results.Count >= 20)
                    break;
            }

            // نمادی که دقیقاً همان عبارت کاربر است، بالای فهرست بیاید
            return results
                .OrderBy(r => string.Equals(PersianSearch.Normalize(r.Symbol), normalized, StringComparison.Ordinal) ? 0 : 1)
                .ToList();
        }
    }

    /// <summary>کد گروه صنعتی نماد (cSecVal) از صفحهٔ اطلاعات نماد در tsetmc؛ اگر نبود null.</summary>
    public async Task<int?> GetIndustryGroupAsync(string insCode, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(insCode))
            return null;

        var body = await GetAsync(InfoBase + Uri.EscapeDataString(insCode), ct);

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            throw new TsetmcException("پاسخ سرویس نمادها ساختار مورد انتظار را نداشت.");
        }

        using (doc)
        {
            if (!doc.RootElement.TryGetProperty("instrumentInfo", out var info) ||
                !info.TryGetProperty("sector", out var sector))
                return null;

            return int.TryParse(Str(sector, "cSecVal"), out var code) ? code : null;
        }
    }

    private async Task<string> GetAsync(string url, CancellationToken ct)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                if (!response.IsSuccessStatusCode)
                    throw new TsetmcException($"سرویس نمادها درخواست را رد کرد (کد {(int)response.StatusCode}).");
                return await response.Content.ReadAsStringAsync(ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                throw new TsetmcException("سرویس نمادها به موقع پاسخ نداد. کمی بعد دوباره تلاش کنید.");
            }
            catch (HttpRequestException)
            {
                if (attempt == 0)
                {
                    await Task.Delay(1000, ct);
                    continue;
                }
                throw new TsetmcException("اتصال به سرویس نمادها (tsetmc) برقرار نشد. فقط از داخل ایران در دسترس است.");
            }
        }
    }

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
