using MarketTracker.Application.Prices;
using MarketTracker.Infrastructure.Prices;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;

namespace MarketTracker.Infrastructure;

// DependencyInjection = Infrastructure katmanının servis kayıtları tek bir yerde.
// API'nin Program.cs'inde sadece builder.Services.AddInfrastructure(); demek yeterli.
// (Her katman kendi kayıtlarını bilir; Program.cs şişmez.)
public static class DependencyInjection
{
    // "this IServiceCollection services" → extension method: services.AddInfrastructure() diye çağrılır.
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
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

        return services;
    }
}
