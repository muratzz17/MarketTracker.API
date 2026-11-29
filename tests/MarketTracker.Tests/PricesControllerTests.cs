using MarketTracker.API.Controllers;
using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Application.Prices;

namespace MarketTracker.Tests;

// PricesController testleri: girdi doğrulaması ve sembol temizleme doğru mu?
public class PricesControllerTests
{
    // Sadece "XYZ" bilmeyen sahte servis: her sembole 1 fiyat döner, XYZ'yi bulamaz.
    private sealed class FakePriceService : IPriceService
    {
        public List<string> LastRequested { get; private set; } = new();

        public Task<IReadOnlyList<PriceQuoteDto>> GetPricesAsync(IEnumerable<string> symbols, CancellationToken cancellationToken = default)
        {
            LastRequested = symbols.ToList();
            IReadOnlyList<PriceQuoteDto> result = LastRequested
                .Where(s => s != "XYZ")
                .Select(s => new PriceQuoteDto(s, s, 1m, null, null, "USD", [], DateTime.UtcNow))
                .ToList();
            return Task.FromResult(result);
        }
    }

    [Fact]
    public void ParseSymbols_BosluklariTemizlemeli_BuyukHarfYapmali_TekrarlariSilmeli()
    {
        var result = PricesController.ParseSymbols(" btc-usd, BTC-USD ,thyao.is,, ");

        Assert.Equal(new[] { "BTC-USD", "THYAO.IS" }, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" , ,")]
    public async Task SembolYoksa_BadRequestFirlatmali(string? symbols)
    {
        var controller = new PricesController(new FakePriceService());

        await Assert.ThrowsAsync<BadRequestException>(() => controller.GetMany(symbols, CancellationToken.None));
    }

    [Fact]
    public async Task CokFazlaSembol_BadRequestFirlatmali()
    {
        var controller = new PricesController(new FakePriceService());
        var tooMany = string.Join(",", Enumerable.Range(1, PricesController.MaxSymbols + 1).Select(i => $"S{i}"));

        await Assert.ThrowsAsync<BadRequestException>(() => controller.GetMany(tooMany, CancellationToken.None));
    }

    [Fact]
    public async Task OlmayanTekSembol_NotFoundFirlatmali()
    {
        var controller = new PricesController(new FakePriceService());

        await Assert.ThrowsAsync<NotFoundException>(() => controller.GetOne("xyz", CancellationToken.None));
    }

    [Fact]
    public async Task GetOne_SembolBuyukHarfeCevrilipIstenmeli()
    {
        var fake = new FakePriceService();
        var controller = new PricesController(fake);

        await controller.GetOne("btc-usd", CancellationToken.None);

        Assert.Equal(new[] { "BTC-USD" }, fake.LastRequested);
    }
}
