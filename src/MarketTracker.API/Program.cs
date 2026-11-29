using MarketTracker.Infrastructure;
using Scalar.AspNetCore;

// Program.cs = API'nin giriş kapısı. İki bölümden oluşur:
//   1) builder.Services...  → servisleri kaydet (DI)
//   2) app.Use.../Map...    → gelen isteğin geçeceği yolu (pipeline) kur

var builder = WebApplication.CreateBuilder(args);

// ── 1) SERVİSLER ──
builder.Services.AddControllers();     // Controllers klasöründeki sınıfları endpoint yap
builder.Services.AddOpenApi();         // API dokümanı (/openapi/v1.json)
builder.Services.AddInfrastructure();  // Yahoo fiyat servisi + önbellek (Infrastructure/DependencyInjection.cs)

var app = builder.Build();

// ── 2) İSTEK YOLU (pipeline) ──
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();              // /openapi/v1.json
    app.MapScalarApiReference();   // /scalar → tarayıcıda test ekranı

    // Ana adrese girilince test ekranına yönlendir.
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
}

app.MapControllers();

app.Run();
