using MarketTracker.Application.Prices;
using MarketTracker.Infrastructure.Prices;
using Microsoft.Extensions.Caching.Memory;

namespace MarketTracker.Tests;

// CachedPriceService testleri: önbellek gerçekten Yahoo'ya giden istekleri azaltıyor mu?
//
// Gerçek Yahoo'ya istek atmıyoruz (yavaş olur, internet ister, sonuç her seferinde değişir).
// Onun yerine SAHTE (fake) bir servis kullanıyoruz: kaç kere çağrıldığını sayıyor.
// Interface (IPriceService) sayesinde gerçeğini sahtesiyle değiştirmek bu kadar kolay.
public class CachedPriceServiceTests
{
    // Sahte fiyat servisi: her sembole 100 fiyat döner, çağrıları kaydeder.
    private sealed class FakePriceService : IPriceService
    {
        public int CallCount { get; private set; }
        public List<List<string>> RequestedSymbols { get; } = new();

        public Task<IReadOnlyList<PriceQuoteDto>> GetPricesAsync(IEnumerable<string> symbols, CancellationToken cancellationToken = default)
        {
            var list = symbols.ToList();
            CallCount++;
            RequestedSymbols.Add(list);

            IReadOnlyList<PriceQuoteDto> result = list
                .Select(s => new PriceQuoteDto(s, s, 100m, 99m, 1.01m, "USD", [], DateTime.UtcNow))
                .ToList();
            return Task.FromResult(result);
        }
    }

    private static (CachedPriceService service, FakePriceService fake) CreateService()
    {
        var fake = new FakePriceService();
        var cache = new MemoryCache(new MemoryCacheOptions());
        return (new CachedPriceService(fake, cache), fake);
    }

    [Fact]
    public async Task AyniSembolIkiKezIstenirse_AsilServisSadeceBirKezCagrilmali()
    {
        var (service, fake) = CreateService();

        await service.GetPricesAsync(["BTC-USD"]);
        await service.GetPricesAsync(["BTC-USD"]); // ikinci istek önbellekten gelmeli

        Assert.Equal(1, fake.CallCount);
    }

    [Fact]
    public async Task OnbellekteOlmayanlar_SadeceEksiklerIstenmeli()
    {
        var (service, fake) = CreateService();

        await service.GetPricesAsync(["BTC-USD"]);
        await service.GetPricesAsync(["BTC-USD", "ETH-USD"]); // BTC önbellekte, sadece ETH istenmeli

        Assert.Equal(2, fake.CallCount);
        Assert.Equal(new[] { "ETH-USD" }, fake.RequestedSymbols[1]);
    }

    [Fact]
    public async Task Sonuclar_IstenenSiradaDonmeli()
    {
        var (service, _) = CreateService();
        await service.GetPricesAsync(["ETH-USD"]); // ETH önce önbelleğe girsin

        var result = await service.GetPricesAsync(["BTC-USD", "ETH-USD", "SOL-USD"]);

        Assert.Equal(new[] { "BTC-USD", "ETH-USD", "SOL-USD" }, result.Select(q => q.Symbol));
    }
}
