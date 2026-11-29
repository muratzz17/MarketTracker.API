using MarketTracker.Application.Common.Exceptions;
using MarketTracker.Infrastructure.Watchlist;

namespace MarketTracker.Tests;

public class WatchlistServiceTests
{
    private static readonly StaticPriceService Prices = new(new()
    {
        ["BTC-USD"] = (60000m, "USD"),
        ["THYAO.IS"] = (314m, "TRY"),
        ["AAPL"] = (230m, "USD"),
    });

    [Fact]
    public async Task Add_SembolKucukHarfleGelseBileBuyukHarfKaydedilmeli()
    {
        var service = new WatchlistService(TestDb.Create(), new FakeCurrentUser(), Prices);

        var item = await service.AddAsync(" thyao.is ");

        Assert.Equal("THYAO.IS", item.Symbol);
        Assert.Equal(314m, item.Quote!.Price);
    }

    [Fact]
    public async Task Add_AyniSembolIkinciKez_ConflictFirlatmali()
    {
        var service = new WatchlistService(TestDb.Create(), new FakeCurrentUser(), Prices);
        await service.AddAsync("BTC-USD");

        await Assert.ThrowsAsync<ConflictException>(() => service.AddAsync("btc-usd"));
    }

    [Fact]
    public async Task Add_OlmayanSembol_NotFoundFirlatmali()
    {
        var service = new WatchlistService(TestDb.Create(), new FakeCurrentUser(), Prices);

        await Assert.ThrowsAsync<NotFoundException>(() => service.AddAsync("YOKBOYLE"));
    }

    [Fact]
    public async Task KullanicilarBirbirininListesiniGormemeli()
    {
        var db = TestDb.Create();
        var murat = new WatchlistService(db, new FakeCurrentUser(1), Prices);
        var ayse = new WatchlistService(db, new FakeCurrentUser(2), Prices);

        await murat.AddAsync("BTC-USD");
        await ayse.AddAsync("AAPL");
        await ayse.AddAsync("BTC-USD"); // farklı kullanıcı aynı sembolü ekleyebilir

        var muratList = await murat.GetAsync(includePrices: false);
        Assert.Equal(new[] { "BTC-USD" }, muratList.Select(i => i.Symbol));

        // Murat, Ayşe'nin AAPL'ını silemez (kendi listesinde yok)
        await Assert.ThrowsAsync<NotFoundException>(() => murat.RemoveAsync("AAPL"));
    }

    [Fact]
    public async Task Reorder_YeniSiraKaydedilmeli()
    {
        var service = new WatchlistService(TestDb.Create(), new FakeCurrentUser(), Prices);
        await service.AddAsync("BTC-USD");
        await service.AddAsync("THYAO.IS");
        await service.AddAsync("AAPL");

        await service.ReorderAsync(["AAPL", "BTC-USD"]); // THYAO gönderilmedi → sona

        var list = await service.GetAsync(includePrices: false);
        Assert.Equal(new[] { "AAPL", "BTC-USD", "THYAO.IS" }, list.Select(i => i.Symbol));
    }

    [Fact]
    public async Task SetPosition_SifirMiktarPortfoydenCikarmali()
    {
        var service = new WatchlistService(TestDb.Create(), new FakeCurrentUser(), Prices);
        await service.AddAsync("THYAO.IS");

        var withPosition = await service.SetPositionAsync("THYAO.IS", 20, 312);
        Assert.Equal(20m, withPosition.Quantity);
        Assert.Equal(312m, withPosition.AverageCost);

        var cleared = await service.SetPositionAsync("THYAO.IS", 0, 312);
        Assert.Null(cleared.Quantity);
        Assert.Null(cleared.AverageCost);
    }

    [Fact]
    public async Task SetPosition_NegatifDeger_BadRequestFirlatmali()
    {
        var service = new WatchlistService(TestDb.Create(), new FakeCurrentUser(), Prices);
        await service.AddAsync("BTC-USD");

        await Assert.ThrowsAsync<BadRequestException>(() => service.SetPositionAsync("BTC-USD", -1, null));
    }
}
