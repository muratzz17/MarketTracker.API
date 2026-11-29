using MarketTracker.Application.Auth;
using MarketTracker.Application.Prices;

namespace MarketTracker.Tests;

// Testlerde ortak kullanılan sahte (fake) sınıflar.

// Sahte "giriş yapmış kullanıcı": Id'yi testte biz belirliyoruz.
public sealed class FakeCurrentUser(int id = 1) : ICurrentUser
{
    public int Id { get; set; } = id;
}

// Sabit fiyatlar dönen sahte fiyat servisi. Tabloda olmayan sembol "bulunamadı" sayılır.
public sealed class StaticPriceService(Dictionary<string, (decimal Price, string Currency)> prices) : IPriceService
{
    public Dictionary<string, (decimal Price, string Currency)> Prices { get; } = prices;

    public Task<IReadOnlyList<PriceQuoteDto>> GetPricesAsync(IEnumerable<string> symbols, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<PriceQuoteDto> result = symbols
            .Where(Prices.ContainsKey)
            .Select(s => new PriceQuoteDto(s, s + " Test", Prices[s].Price, null, null, Prices[s].Currency, [], DateTime.UtcNow))
            .ToList();
        return Task.FromResult(result);
    }
}
