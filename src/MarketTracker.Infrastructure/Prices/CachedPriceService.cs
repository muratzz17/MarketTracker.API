using MarketTracker.Application.Prices;
using Microsoft.Extensions.Caching.Memory;

namespace MarketTracker.Infrastructure.Prices;

// CachedPriceService = ÖNBELLEK (cache) katmanı. "Decorator pattern" örneği.
//
// Fikir: Asıl işi yapan servisi (YahooPriceService) SARMALAYIP önüne bir önbellek koyuyoruz.
//   İstemci → CachedPriceService → (önbellekte var mı?) → yoksa → YahooPriceService → Yahoo
//
// Neden? 1000 kullanıcı aynı anda BTC'ye bakarsa Yahoo'ya 1000 istek değil,
// 15 saniyede bir TEK istek gider. Hem hızlı olur hem Yahoo bizi engellemez.
//
// İkisi de IPriceService'i uyguluyor; Controller hangisiyle konuştuğunu bilmiyor.
public class CachedPriceService : IPriceService
{
    // Önbellekte ne kadar tutulsun? Fiyatlar canlı olduğu için kısa tutuyoruz.
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(15);

    private readonly IPriceService _inner; // asıl servis (Yahoo)
    private readonly IMemoryCache _cache;

    public CachedPriceService(IPriceService inner, IMemoryCache cache)
    {
        _inner = inner;
        _cache = cache;
    }

    public async Task<IReadOnlyList<PriceQuoteDto>> GetPricesAsync(IEnumerable<string> symbols, CancellationToken cancellationToken = default)
    {
        var symbolList = symbols.ToList();
        var result = new List<PriceQuoteDto>();
        var missing = new List<string>();

        // 1) Önbellekte olanları oradan al, olmayanları not et.
        foreach (var symbol in symbolList)
        {
            if (_cache.TryGetValue(CacheKey(symbol), out PriceQuoteDto? cached) && cached is not null)
                result.Add(cached);
            else
                missing.Add(symbol);
        }

        // 2) Eksikleri asıl servisten (Yahoo) tek seferde iste ve önbelleğe koy.
        if (missing.Count > 0)
        {
            var fresh = await _inner.GetPricesAsync(missing, cancellationToken);
            foreach (var quote in fresh)
            {
                _cache.Set(CacheKey(quote.Symbol), quote, CacheDuration);
                result.Add(quote);
            }
        }

        // 3) İstemcinin istediği sırayla döndür.
        return symbolList
            .Select(s => result.FirstOrDefault(q => q.Symbol == s))
            .OfType<PriceQuoteDto>()
            .ToList();
    }

    private static string CacheKey(string symbol) => $"price:{symbol}";
}
