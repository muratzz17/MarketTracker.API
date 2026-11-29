using MarketTracker.Application.Alerts;
using MarketTracker.Application.Auth;
using MarketTracker.Application.Portfolio;
using MarketTracker.Application.Watchlist;
using MarketTracker.Application.Prices;
using MarketTracker.Domain.Entities;
using MarketTracker.Infrastructure.Alerts;
using MarketTracker.Infrastructure.Auth;
using MarketTracker.Infrastructure.Portfolio;
using MarketTracker.Infrastructure.Watchlist;
using MarketTracker.Infrastructure.Persistence;
using MarketTracker.Infrastructure.Prices;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MarketTracker.Infrastructure;

// DependencyInjection = Infrastructure katmanının servis kayıtları tek bir yerde.
// API'nin Program.cs'inde sadece builder.Services.AddInfrastructure(); demek yeterli.
// (Her katman kendi kayıtlarını bilir; Program.cs şişmez.)
public static class DependencyInjection
{
    // "this IServiceCollection services" → extension method: services.AddInfrastructure() diye çağrılır.
    // IConfiguration: appsettings.json'daki ayarlar (bağlantı cümlesi vb.)
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // ── VERİTABANI (PostgreSQL + EF Core) ──
        // Bağlantı cümlesi appsettings.Development.json → "ConnectionStrings:Default"
        // (Sunucuda ise ortam değişkeninden gelir: ConnectionStrings__Default=...)
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException(
                "Veritabanı bağlantı cümlesi bulunamadı. appsettings.Development.json içinde 'ConnectionStrings:Default' ayarını kontrol et.");

        // AddDbContext: her HTTP isteği için bir AppDbContext oluşturur (Scoped), istek bitince kapatır.
        // (Mac uygulamasında IDbContextFactory kullanmıştık; web'de "istek başına bir DbContext" standart yoldur.)
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        // ── KİMLİK DOĞRULAMA (JWT) ──
        // Options Pattern: appsettings'teki "Jwt" bölümünü JwtOptions sınıfına bağla.
        // Servisler IOptions<JwtOptions> isteyerek bu ayarlara ulaşır.
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<JwtTokenService>();
        services.AddSingleton<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();
        services.AddScoped<IAuthService, AuthService>();

        // ── FİYATLAR ──
        services.AddMemoryCache();

        // Typed HttpClient: YahooPriceService'e adresi ve başlıkları hazır bir HttpClient verilir.
        // AddHttpClient, HttpClient'ları havuzdan yönetir (her istekte yeni bağlantı açıp kaynak tüketmez).
        services.AddHttpClient<YahooPriceService>(client =>
        {
            client.BaseAddress = new Uri("https://query1.finance.yahoo.com/");
            client.Timeout = TimeSpan.FromSeconds(10);
            // Yahoo, User-Agent başlığı olmayan istekleri reddediyor.
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 MarketTrackerAPI/1.0");
        });

        // IPriceService istenince: önbellekli servis, içinde Yahoo servisi (Decorator).
        services.AddScoped<IPriceService>(sp => new CachedPriceService(
            sp.GetRequiredService<YahooPriceService>(),
            sp.GetRequiredService<IMemoryCache>()));

        // ── KULLANICI VERİLERİ ──
        services.AddScoped<IWatchlistService, WatchlistService>();
        services.AddScoped<IPortfolioService, PortfolioService>();
        services.AddScoped<IAlertService, AlertService>();

        // Arka plan servisi: API açık olduğu sürece 30 sn'de bir alarmları kontrol eder.
        services.AddHostedService<AlertCheckerService>();

        return services;
    }
}
