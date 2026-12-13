using System.Net;
using System.Text.RegularExpressions;

namespace Sahamtahlil.Host.Financials.Import.Iccima;

public sealed class IccimaException : Exception
{
    public IccimaException(string message, Exception? inner = null) : base(message, inner) { }
}

public sealed class IccimaShamekhDocument
{
    public string Title { get; init; } = "";
    public string PostUrl { get; init; } = "";
    public string PdfUrl { get; init; } = "";
    public byte[] PdfBytes { get; init; } = [];
}

/// <summary>
/// خواندن گزارش‌های ماهانهٔ شامخ از سایت اتاق بازرگانی ایران (iccima.ir):
/// صفحهٔ فهرست → صفحهٔ گزارش → لینک PDF → دانلود فایل.
/// </summary>
public sealed class IccimaShamekhClient
{
    public const string ListingUrl =
        "https://iccima.ir/%da%af%d8%b2%d8%a7%d8%b1%d8%b4-%d9%87%d8%a7/%da%af%d8%b2%d8%a7%d8%b1%d8%b4-%d9%87%d8%a7%db%8c-%d9%85%d8%b1%da%a9%d8%b2-%d8%a2%d9%85%d8%a7%d8%b1/%d8%b7%d8%b1%d8%ad-%d8%b4%d8%a7%d9%85%d8%ae/";

    private const int MaxPdfBytes = 30 * 1024 * 1024;
    private const string AllowedHost = "iccima.ir";

    private static readonly Regex AnchorPattern = new(
        @"<a\s[^>]*href\s*=\s*[""']([^""']+)[""'][^>]*>(.*?)</a>",
        RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex OgTitlePattern = new(
        @"<meta\s+property=""og:title""\s+content=""([^""]*)""",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TitleTagPattern = new(
        @"<title>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly HttpClient _http;

    public IccimaShamekhClient()
    {
        var handler = new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli
        };
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(90) };
        _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent",
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36");
        _http.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", "fa-IR,fa;q=0.9,en;q=0.8");
    }

    /// <summary>لینک همهٔ گزارش‌های منتشرشده در صفحهٔ فهرست اتاق (جدیدترین اول).</summary>
    public async Task<List<ShamekhListingEntry>> ListAsync(CancellationToken ct = default)
    {
        var html = await GetHtmlAsync(ListingUrl, ct);
        var entries = ShamekhPdfParser.ParseListing(html, ListingUrl);
        if (entries.Count == 0)
            throw new IccimaException("در صفحهٔ فهرست اتاق، لینک گزارش شامخ پیدا نشد.");
        return entries;
    }

    /// <summary>آخرین گزارش منتشرشده را می‌خواند؛ اگر نشانی داده شود همان نشانی.</summary>
    public async Task<IccimaShamekhDocument> ReadAsync(string? url, CancellationToken ct = default)
    {
        var pageUrl = string.IsNullOrWhiteSpace(url) ? ListingUrl : ValidateUrl(url.Trim());

        if (IsPdf(pageUrl))
        {
            var bytes = await DownloadAsync(pageUrl, ct);
            return new IccimaShamekhDocument { Title = "", PostUrl = pageUrl, PdfUrl = pageUrl, PdfBytes = bytes };
        }

        var html = await GetHtmlAsync(pageUrl, ct);

        if (ShamekhPdfParser.LooksLikeListing(html))
        {
            var latest = FindLatestReport(html, pageUrl);
            pageUrl = latest.Url;
            html = await GetHtmlAsync(pageUrl, ct);
        }

        var title = ExtractTitle(html);
        var pdfUrl = FindPdfUrl(html, pageUrl)
            ?? throw new IccimaException("در صفحهٔ گزارش، لینک PDF پیدا نشد.");

        var pdfBytes = await DownloadAsync(pdfUrl, ct);
        return new IccimaShamekhDocument
        {
            Title = title,
            PostUrl = pageUrl,
            PdfUrl = pdfUrl,
            PdfBytes = pdfBytes
        };
    }

    private static string ValidateUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
            throw new IccimaException("نشانی معتبر نیست؛ آدرس کامل صفحهٔ گزارش را وارد کنید.");

        if (!string.Equals(uri.Host, AllowedHost, StringComparison.OrdinalIgnoreCase) &&
            !uri.Host.EndsWith("." + AllowedHost, StringComparison.OrdinalIgnoreCase))
            throw new IccimaException("تنها نشانی‌های سایت اتاق بازرگانی ایران (iccima.ir) پذیرفته می‌شوند.");

        return uri.ToString();
    }

    private static bool IsPdf(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        Uri.UnescapeDataString(uri.AbsolutePath).EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);

    private async Task<string> GetHtmlAsync(string url, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, ct);
        if (!response.IsSuccessStatusCode)
            throw new IccimaException($"دریافت صفحه از اتاق بازرگانی ناموفق بود (کد {(int)response.StatusCode}).");
        return await response.Content.ReadAsStringAsync(ct);
    }

    private async Task<byte[]> DownloadAsync(string url, CancellationToken ct)
    {
        using var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
            throw new IccimaException($"دانلود فایل PDF ناموفق بود (کد {(int)response.StatusCode}).");

        if (response.Content.Headers.ContentLength is > MaxPdfBytes)
            throw new IccimaException("حجم فایل PDF بیش از حد مجاز است.");

        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > MaxPdfBytes)
                throw new IccimaException("حجم فایل PDF بیش از حد مجاز است.");
        }
        return buffer.ToArray();
    }

    private static (string Url, string Title) FindLatestReport(string html, string basePage)
    {
        var baseUri = new Uri(basePage);
        foreach (Match match in AnchorPattern.Matches(html))
        {
            var href = WebUtility.HtmlDecode(match.Groups[1].Value).Trim();
            var text = CleanText(match.Groups[2].Value);

            if (!text.Contains("شامخ", StringComparison.Ordinal) && !text.Contains("PMI", StringComparison.Ordinal))
                continue;

            if (!Uri.TryCreate(baseUri, href, out var uri) || IsPdf(uri.ToString()))
                continue;

            var info = ShamekhPdfParser.ParseTitle(text);
            if (info.PeriodYear is null || info.PeriodMonth is null)
                continue;

            return (uri.ToString(), text);
        }

        throw new IccimaException("در صفحهٔ فهرست، لینک گزارش شامخ پیدا نشد.");
    }

    private static string ExtractTitle(string html)
    {
        var m = OgTitlePattern.Match(html);
        if (!m.Success)
            m = TitleTagPattern.Match(html);

        if (!m.Success)
            return "";

        var title = WebUtility.HtmlDecode(m.Groups[1].Value).Trim();
        var dash = title.IndexOf(" - اتاق", StringComparison.Ordinal);
        return dash > 0 ? title[..dash].Trim() : title;
    }

    private static string? FindPdfUrl(string html, string basePage)
    {
        var baseUri = new Uri(basePage);
        foreach (Match match in AnchorPattern.Matches(html))
        {
            var href = WebUtility.HtmlDecode(match.Groups[1].Value).Trim();
            if (!href.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                continue;

            if (Uri.TryCreate(baseUri, href, out var uri))
                return uri.ToString();
        }
        return null;
    }

    private static string CleanText(string html) =>
        Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")), @"\s+", " ").Trim();
}
