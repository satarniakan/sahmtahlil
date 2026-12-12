using System.Net;
using System.Net.Sockets;

namespace Sahamtahlil.Host.Financials.Import;

/// <summary>
/// ساخت handler شبکه با بازگشت به IP قفل‌شده وقتی DNS محلی پاسخ نمی‌دهد
/// (DNS شبکهٔ داخلی ۱۰.۲۵۵.۱.۱ برای دامنه‌های کدال/تست‌ام‌سی در بازه‌هایی از کار می‌افتد).
/// DNS گاهی چند IP برمی‌گرداند که بعضی‌شان بی‌پاسخ‌اند؛ برای همین هر نامزد با مهلت
/// کوتاه امتحان می‌شود و IP قفل‌شدهٔ معلوم‌السلامت اول از همه. بررسی گواهی TLS
/// همچنان با نام میزبان اصلی انجام می‌شود.
/// </summary>
public static class PinnedDnsConnector
{
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(2.5);

    public static SocketsHttpHandler CreateHandler(
        IReadOnlyDictionary<string, string> fallbackIps,
        TimeSpan? connectTimeout = null) =>
        new()
        {
            UseProxy = false,
            AllowAutoRedirect = true,
            AutomaticDecompression = DecompressionMethods.All,
            ConnectTimeout = connectTimeout ?? TimeSpan.FromSeconds(20),
            ConnectCallback = (context, ct) => ConnectAsync(context, ct, fallbackIps)
        };

    private static async ValueTask<Stream> ConnectAsync(
        SocketsHttpConnectionContext context,
        CancellationToken ct,
        IReadOnlyDictionary<string, string> fallbackIps)
    {
        var host = context.DnsEndPoint.Host;
        var port = context.DnsEndPoint.Port;

        var candidates = new List<IPAddress>();
        if (fallbackIps.TryGetValue(host, out var pinned) && IPAddress.TryParse(pinned, out var pinnedIp))
            candidates.Add(pinnedIp);

        if (!IPAddress.TryParse(host, out var literal))
        {
            try
            {
                var resolved = await Dns.GetHostAddressesAsync(host, ct);
                candidates.AddRange(resolved
                    .OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1)
                    .Where(a => !candidates.Contains(a)));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // شکست DNS اینجا مدیریت می‌شود؛ شاید فقط IP قفل‌شده جواب بدهد
            }
        }
        else
        {
            candidates.Add(literal);
        }

        if (candidates.Count == 0)
            throw new HttpRequestException($"نشانی اینترنتی «{host}» قابل تبدیل به IP نبود (DNS پاسخ نداد).");

        Exception? lastError = null;
        foreach (var candidate in candidates)
        {
            var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                using var attempt = CancellationTokenSource.CreateLinkedTokenSource(ct);
                attempt.CancelAfter(AttemptTimeout);
                await socket.ConnectAsync(new IPEndPoint(candidate, port), attempt.Token);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException)
            {
                socket.Dispose();
                lastError = ex;
                if (ct.IsCancellationRequested)
                    throw;
            }
        }

        throw new HttpRequestException(
            $"اتصال به «{host}» با هیچ‌کدام از نشانی‌ها برقرار نشد.", lastError);
    }
}
