using MarketTracker.API.Extensions;
using MarketTracker.API.Middleware;
using MarketTracker.Application.Common;
using MarketTracker.Infrastructure;
using MarketTracker.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

// Program.cs = API'nin giriş kapısı. İki bölümden oluşur:
//   1) builder.Services...  → servisleri kaydet (DI)
//   2) app.Use.../Map...    → gelen isteğin geçeceği yolu (pipeline) kur

var builder = WebApplication.CreateBuilder(args);

// ── 1) SERVİSLER ──
builder.Services
    .AddControllers()
    // Enum'lar JSON'da sayı (0, 1) yerine okunur yazıyla gitsin: "direction": "Above"
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()))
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

builder.Services.AddOpenApiWithJwt();                       // API dokümanı (/openapi/v1.json) + Scalar'da token alanı
builder.Services.AddInfrastructure(builder.Configuration);   // PostgreSQL, Yahoo, önbellek, AuthService (Infrastructure/DependencyInjection.cs)
builder.Services.AddJwtAuthentication(builder.Configuration); // JWT doğrulama (Extensions/AuthenticationExtensions.cs)

var app = builder.Build();

// Geliştirme ortamında: API açılırken bekleyen migration'ları veritabanına OTOMATİK uygula.
// (Böylece "dotnet ef migrations add ..." sonrası ayrıca "database update" yazmasan da tablolar oluşur.)
// Canlı sunucuda varsayılan olarak KAPALI; Docker'da "Database__MigrateOnStartup=true" ile açılır
// (docker-compose.yml bunu ayarlıyor → konteyner ilk açılışta tabloları kendisi oluşturur).
if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    try
    {
        db.Database.Migrate();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Veritabanı migration'ları uygulanamadı. Postgres.app açık mı?");
    }
}

// ── 2) İSTEK YOLU (pipeline) — SIRA ÖNEMLİ! ──
// İstek yukarıdan aşağı, cevap aşağıdan yukarı geçer.

app.UseMiddleware<RequestLoggingMiddleware>();    // 1. her isteği ve süresini logla (en dışta: her şeyi ölçer)
app.UseMiddleware<ExceptionHandlingMiddleware>(); // 2. aşağıda fırlatılan her hatayı yakala → ApiResponse
app.UseAuthentication();                          // 3. "Authorization: Bearer ..." başlığındaki token'ı oku/doğrula → kullanıcı kim?
app.UseAuthorization();                           // 4. [Authorize] olan endpoint'lerde: giriş yapılmış mı?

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
