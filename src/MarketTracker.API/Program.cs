using MarketTracker.API.Middleware;
using MarketTracker.Application.Common;
using MarketTracker.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Scalar.AspNetCore;

// Program.cs = API'nin giriş kapısı. İki bölümden oluşur:
//   1) builder.Services...  → servisleri kaydet (DI)
//   2) app.Use.../Map...    → gelen isteğin geçeceği yolu (pipeline) kur

var builder = WebApplication.CreateBuilder(args);

// ── 1) SERVİSLER ──
builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // [ApiController], gelen istek kurallara uymazsa (ör. sayı beklenen yere yazı) otomatik 400 döner.
        // Varsayılan cevap ASP.NET'in kendi formatında (ProblemDetails). Biz onu da kendi ApiResponse
        // kalıbımıza çeviriyoruz ki istemciler TEK bir formatla uğraşsın.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .SelectMany(entry => entry.Value!.Errors.Select(e => $"{entry.Key}: {e.ErrorMessage}"))
                .ToList();

            return new BadRequestObjectResult(ApiResponse<object>.Fail("İstek geçersiz.", errors));
        };
    });

builder.Services.AddOpenApi();         // API dokümanı (/openapi/v1.json)
builder.Services.AddInfrastructure();  // Yahoo fiyat servisi + önbellek (Infrastructure/DependencyInjection.cs)

var app = builder.Build();

// ── 2) İSTEK YOLU (pipeline) — SIRA ÖNEMLİ! ──
// İstek yukarıdan aşağı, cevap aşağıdan yukarı geçer.

app.UseMiddleware<RequestLoggingMiddleware>();    // 1. her isteği ve süresini logla (en dışta: her şeyi ölçer)
app.UseMiddleware<ExceptionHandlingMiddleware>(); // 2. aşağıda fırlatılan her hatayı yakala → ApiResponse

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar → tarayıcıda test ekranı

    // Ana adrese girilince test ekranına yönlendir.
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
}

app.MapControllers();

// Hiçbir endpoint'e uymayan adresler (ör. /api/yokboyle) → 404, yine ApiResponse kalıbında.
app.MapFallback(() => Results.NotFound(ApiResponse<object>.Fail("Böyle bir adres yok.")))
   .ExcludeFromDescription();

app.Run();

// Testlerin Program sınıfına erişebilmesi için (ileride entegrasyon testleri: WebApplicationFactory<Program>).
public partial class Program { }
