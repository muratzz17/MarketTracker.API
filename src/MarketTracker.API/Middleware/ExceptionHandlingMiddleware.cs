using MarketTracker.Application.Common;
using MarketTracker.Application.Common.Exceptions;

namespace MarketTracker.API.Middleware;

// ExceptionHandlingMiddleware = GLOBAL HATA YAKALAYICI.
//
// ─── Middleware nedir? ───
// Her HTTP isteği, Program.cs'te sırayla eklenen "ara katmanlardan" (middleware) geçerek controller'a ulaşır,
// cevap da aynı yoldan geri döner. Bir boru hattı (pipeline) gibi:
//
//   İstek → [RequestLogging] → [ExceptionHandling] → [Controller]
//   Cevap ← [RequestLogging] ← [ExceptionHandling] ← [Controller]
//
// Her middleware "next(context)" ile bir sonrakini çağırır. Biz bu çağrıyı try/catch içine aldığımız için
// sonraki katmanlarda (controller, servisler) fırlatılan HER hata burada yakalanır.
//
// Sonuç: Hiçbir controller'da try/catch yazmamıza gerek kalmaz; hata cevapları hep aynı kalıpta olur:
//   { "success": false, "data": null, "message": "XYZ için fiyat bulunamadı.", "errors": null }
//
// (Not: .NET 8+ ile gelen IExceptionHandler arayüzü de aynı işi yapar. Middleware'i kendimiz yazarak
//  mantığını görmüş oluyoruz.)
public class ExceptionHandlingMiddleware(
    RequestDelegate next,                          // pipeline'daki bir sonraki adım
    ILogger<ExceptionHandlingMiddleware> logger,   // loglama
    IHostEnvironment environment)                  // Development mı Production mı?
{
    // ASP.NET her istekte InvokeAsync'i çağırır.
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context); // isteği bir sonraki katmana ilet (sonunda controller'a ulaşır)
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // İstemci bağlantıyı kendisi kesti (sayfayı kapattı vb.). Hata değil; sadece bilgi logu.
            logger.LogInformation("İstek istemci tarafından iptal edildi: {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        catch (AppException ex)
        {
            // BİZİM fırlattığımız beklenen hatalar (400, 404...). Warning seviyesi yeter.
            logger.LogWarning("{StatusCode} {Method} {Path}: {Message}",
                ex.StatusCode, context.Request.Method, context.Request.Path, ex.Message);

            await WriteErrorAsync(context, ex.StatusCode, ex.Message, ex.Errors);
        }
        catch (Exception ex)
        {
            // BEKLENMEYEN hata (bug, Yahoo'nun cevabı bozuk, veritabanı çöktü...).
            // Tüm detayları (stack trace dahil) LOGA yaz; istemciye ise genel bir mesaj ver.
            // Neden? Kod detayları dışarı sızarsa güvenlik açığı olur.
            logger.LogError(ex, "Beklenmeyen hata: {Method} {Path}", context.Request.Method, context.Request.Path);

            // Geliştirme ortamında hatanın kendisini de gösterelim ki hızlı çözebilelim.
            var errors = environment.IsDevelopment() ? new List<string> { ex.Message } : null;

            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError,
                "Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar dene.", errors);
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string message, List<string>? errors)
    {
        // Cevabın bir kısmı zaten gönderilmeye başladıysa artık değiştiremeyiz.
        if (context.Response.HasStarted) return;

        context.Response.StatusCode = statusCode;
        // WriteAsJsonAsync: nesneyi JSON'a çevirip cevaba yazar (camelCase: "success", "message"...).
        await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail(message, errors));
    }
}
