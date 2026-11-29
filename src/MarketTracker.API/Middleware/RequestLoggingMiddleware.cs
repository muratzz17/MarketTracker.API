using System.Diagnostics;

namespace MarketTracker.API.Middleware;

// RequestLoggingMiddleware = her isteği ve ne kadar sürdüğünü loglar:
//
//   info: GET /api/prices?symbols=BTC-USD → 200 (34 ms)
//
// Pipeline'ın EN BAŞINDA durur (Program.cs'e bak): böylece isteğin tamamını
// (hata yakalayıcı dahil) ölçer ve en son durum kodunu (200, 404, 500...) görür.
public class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Stopwatch: süre ölçer (kronometre).
        var stopwatch = Stopwatch.StartNew();

        await next(context); // isteği işle (controller'a kadar git, cevapla geri gel)

        stopwatch.Stop();

        // Yapısal loglama: {Method} gibi yer tutucular ayrı alanlar olarak saklanır.
        // İleride loglar bir sisteme (Seq, Elastic...) gönderilirse "StatusCode = 500 olanları göster" gibi filtrelenebilir.
        logger.LogInformation("{Method} {Path}{Query} → {StatusCode} ({ElapsedMs} ms)",
            context.Request.Method,
            context.Request.Path,
            context.Request.QueryString,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }
}
